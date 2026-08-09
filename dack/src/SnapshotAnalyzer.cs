using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Dack;

public static class SnapshotAnalyzer
{
    public const string AlgorithmVersion = "snapshot-regions-10-ocr-mesh";
    private const int BackgroundTileSize = 32;
    // Candidate grouping can be permissive because oversized connected rules,
    // grids, and panels are rejected structurally before text bands are built.
    // Keeping this too high made thin and gray UI/document text nonphysical.
    private const byte DefiniteInk = 72;
    private const byte PlayableInk = 58;

    public static AnalysisRevision Analyze(
        SnapshotBaseline baseline,
        Image nativeImage,
        IntakeRecipe? recipe = null,
        IEnumerable<IIntakeAnalysisGuideContributor>? guideContributors = null)
    {
        if (nativeImage.GetWidth() != baseline.PixelSize.X || nativeImage.GetHeight() != baseline.PixelSize.Y)
            throw new ArgumentException("Analysis pixels must match the admitted native Snapshot size.", nameof(nativeImage));

        recipe ??= IntakeRecipe.Empty(baseline.Id);
        if (!string.Equals(recipe.SnapshotId, baseline.Id, StringComparison.Ordinal))
            throw new ArgumentException("The Intake Recipe is bound to a different Snapshot.", nameof(recipe));

        AnalysisGuideHints hints = new();
        if (guideContributors is not null)
        {
            foreach (IntakeGuide guide in recipe.Guides.Where(guide => guide.Accepted))
            {
                foreach (IIntakeAnalysisGuideContributor contributor in guideContributors)
                    contributor.Contribute(guide, hints);
            }
        }

        BackgroundField background = BuildBackgroundField(nativeImage, hints.PreferBackground);
        byte[] ink = BuildInkConfidence(nativeImage, background, hints);
        byte[] componentText = BuildTextCandidateMask(nativeImage.GetWidth(), nativeImage.GetHeight(), ink);
        byte[] textInk = BuildPlayableTextMask(nativeImage.GetWidth(), nativeImage.GetHeight(), ink, componentText);
        List<Band> bands = FindTextBandsInLanes(nativeImage.GetWidth(), nativeImage.GetHeight(), textInk);
        List<AnalysisRegion> regions = [];

        foreach (Band band in bands)
        {
            AnalysisRegion[] glyphs = BuildRuns(baseline.Id, AnalysisRegionKind.Glyph, band, textInk, nativeImage.GetWidth(), 1, 52, DefiniteInk, 1);
            // Word collision uses the playable mask, rather than only the
            // high-confidence connected-component mask. This admits muted UI
            // and document text after structural rules have been removed.
            AnalysisRegion[] words = BuildRuns(baseline.Id, AnalysisRegionKind.Word, band, textInk, nativeImage.GetWidth(), WordGap(band), 280, PlayableInk, WordColumnInk(band));
            words = words.Select(word => word with
            {
                MemberIds = glyphs
                    .Where(glyph => word.Bounds.Grow(1).HasPoint(glyph.Bounds.GetCenter()))
                    .Select(glyph => glyph.Id)
                    .ToArray()
            }).ToArray();
            regions.AddRange(glyphs);
            regions.AddRange(words);

            Rect2I lineBounds = ExactInkBounds(band.MinX, band.MaxX, band.StartY, band.EndY, textInk, nativeImage.GetWidth(), PlayableInk);
            if (lineBounds.Size.X > 0 && lineBounds.Size.Y > 0)
            {
                PixelRun[] lineRuns = BuildMaskRuns(lineBounds, textInk, nativeImage.GetWidth());
                string[] members = glyphs.Select(region => region.Id).ToArray();
                regions.Add(CreateRegion(baseline.Id, AnalysisRegionKind.Line, lineBounds, lineRuns, members));
                Rect2I platformBounds = new(
                    lineBounds.Position.X,
                    lineBounds.End.Y - 1,
                    lineBounds.Size.X,
                    3);
                regions.Add(CreateRegion(baseline.Id, AnalysisRegionKind.Platform, platformBounds, [], members));
            }
        }

        NormalizeContainedWordProposals(regions);

        TextMeshRevision? textMesh = OcrGuidedTextMeshAnalyzer.TryAnalyze(
            baseline,
            nativeImage,
            ink,
            recipe,
            out string textAnalysisStatus);
        if (textMesh is { Validation.IsValid: true } && textMesh.Words.Count > 0)
            ReplaceTextGeometryWithMesh(baseline.Id, textMesh, regions);

        // A creator-confirmed word map is authoritative. Automatic word
        // detection remains useful as a proposal in the Snapshot Workshop,
        // but gameplay, OCR, and mutation must not silently substitute their
        // own geometry after the creator commits corrected rectangles.
        IntakeRegionGuide[] confirmedWords = recipe.Guides
            .OfType<IntakeRegionGuide>()
            .Where(guide => guide.Accepted
                && guide.Authority == IntakeGuideAuthority.CreatorConfirmed
                && string.Equals(guide.Role, "word", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        if (confirmedWords.Length > 0 && textMesh is null)
        {
            regions.RemoveAll(region => region.Kind == AnalysisRegionKind.Word);
            AnalysisRegion[] glyphs = regions
                .Where(region => region.Kind == AnalysisRegionKind.Glyph)
                .ToArray();
            Rect2I imageBounds = new(Vector2I.Zero, baseline.PixelSize);
            foreach (IntakeRegionGuide guide in confirmedWords)
            {
                Rect2I requested = new(
                    Mathf.RoundToInt(guide.Bounds.Position.X),
                    Mathf.RoundToInt(guide.Bounds.Position.Y),
                    Math.Max(1, Mathf.RoundToInt(guide.Bounds.Size.X)),
                    Math.Max(1, Mathf.RoundToInt(guide.Bounds.Size.Y)));
                Rect2I bounds = requested.Intersection(imageBounds);
                if (bounds.Size.X < 2 || bounds.Size.Y < 2)
                    continue;

                string[] members = glyphs
                    .Where(glyph => bounds.Grow(1).Intersects(glyph.Bounds))
                    .Select(glyph => glyph.Id)
                    .ToArray();
                regions.Add(CreateRegion(
                    baseline.Id,
                    AnalysisRegionKind.Word,
                    bounds,
                    BuildMaskRuns(bounds, textInk, nativeImage.GetWidth()),
                    members));
            }
        }

        regions.AddRange(BuildParagraphs(baseline.Id, regions.Where(region => region.Kind == AnalysisRegionKind.Line).ToArray()));

        AnalysisRegion[] colorObjects = FindColorObjects(baseline.Id, nativeImage, background).ToArray();
        regions.AddRange(colorObjects);
        foreach (AnalysisRegion colorObject in colorObjects)
        {
            int area = colorObject.Bounds.Size.X * colorObject.Bounds.Size.Y;
            if (area >= 480 && colorObject.Bounds.Size.X >= 20 && colorObject.Bounds.Size.Y >= 12)
                regions.Add(CreateRegion(baseline.Id, AnalysisRegionKind.VisualElement, colorObject.Bounds, colorObject.InkRuns, [colorObject.Id]));
        }
        regions.AddRange(FindStructuralUiObjects(baseline.Id, nativeImage.GetWidth(), nativeImage.GetHeight(), ink));
        foreach (Rect2I forced in hints.ForceObjectRegions)
        {
            Rect2I clipped = forced.Intersection(new Rect2I(Vector2I.Zero, baseline.PixelSize));
            if (clipped.Size.X > 0 && clipped.Size.Y > 0)
                regions.Add(CreateRegion(baseline.Id, AnalysisRegionKind.UiObject, clipped, BuildMaskRuns(clipped, ink, nativeImage.GetWidth()), []));
        }

        string recipeSignature = string.Join('|', recipe.Guides.Where(guide => guide.Accepted).Select(GuideSignature));
        string revisionHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            $"{baseline.ContentHash}|{AlgorithmVersion}|{recipe.Version}|{recipeSignature}"))).ToLowerInvariant();
        return new AnalysisRevision(
            $"analysis-{revisionHash[..16]}",
            baseline.Id,
            AlgorithmVersion,
            background,
            ink,
            regions,
            recipe.Guides.Where(guide => guide.Accepted).Select(guide => guide.Id).ToArray(),
            textMesh,
            textAnalysisStatus);
    }

    private static void ReplaceTextGeometryWithMesh(
        string snapshotId,
        TextMeshRevision mesh,
        List<AnalysisRegion> regions)
    {
        AnalysisRegion[] glyphs = regions
            .Where(region => region.Kind == AnalysisRegionKind.Glyph)
            .ToArray();
        regions.RemoveAll(region => region.Kind is AnalysisRegionKind.Word
            or AnalysisRegionKind.Line
            or AnalysisRegionKind.Platform
            or AnalysisRegionKind.Paragraph);

        Dictionary<string, List<string>> glyphOwnership = mesh.Words
            .ToDictionary(word => word.Id, _ => new List<string>(), StringComparer.Ordinal);
        foreach (AnalysisRegion glyph in glyphs)
        {
            TextMeshWord? owner = mesh.Words
                .Where(word => word.CellBounds.Grow(1).Intersects(glyph.Bounds))
                .OrderByDescending(word => word.CellBounds.HasPoint(glyph.Bounds.GetCenter()))
                .ThenByDescending(word => IntersectionArea(word.CellBounds, glyph.Bounds))
                .ThenBy(word => word.ReadingOrder)
                .FirstOrDefault();
            if (owner is not null)
                glyphOwnership[owner.Id].Add(glyph.Id);
        }

        List<AnalysisRegion> words = [];
        foreach (TextMeshWord meshWord in mesh.Words)
        {
            string[] members = glyphOwnership[meshWord.Id].ToArray();
            AnalysisRegion word = new(
                meshWord.Id,
                AnalysisRegionKind.Word,
                meshWord.CellBounds,
                meshWord.InkRuns,
                members,
                Math.Max(meshWord.OcrConfidence, meshWord.InkOccupancy))
            {
                Label = meshWord.Label,
                LabelAuthority = meshWord.LabelAuthority,
                LineId = meshWord.LineId,
                ReadingOrder = meshWord.ReadingOrder
            };
            words.Add(word);
            regions.Add(word);
        }

        foreach (IGrouping<string, AnalysisRegion> lineGroup in words
            .GroupBy(word => word.LineId, StringComparer.Ordinal)
            .OrderBy(group => group.Min(word => word.ReadingOrder)))
        {
            AnalysisRegion[] lineWords = lineGroup.OrderBy(word => word.ReadingOrder).ToArray();
            Rect2I lineBounds = lineWords.Select(word => word.Bounds).Aggregate((left, right) => left.Merge(right));
            string[] glyphMembers = lineWords
                .SelectMany(word => word.MemberIds)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            AnalysisRegion line = CreateRegion(
                snapshotId,
                AnalysisRegionKind.Line,
                lineBounds,
                lineWords.SelectMany(word => word.InkRuns).ToArray(),
                glyphMembers) with
            {
                LineId = lineGroup.Key,
                ReadingOrder = lineWords.Min(word => word.ReadingOrder)
            };
            regions.Add(line);
            regions.Add(CreateRegion(
                snapshotId,
                AnalysisRegionKind.Platform,
                new Rect2I(lineBounds.Position.X, lineBounds.End.Y - 1, lineBounds.Size.X, 3),
                [],
                glyphMembers));
        }
    }

    private static int IntersectionArea(Rect2I left, Rect2I right)
    {
        Rect2I overlap = left.Intersection(right);
        return Math.Max(0, overlap.Size.X) * Math.Max(0, overlap.Size.Y);
    }

    private static void NormalizeContainedWordProposals(List<AnalysisRegion> regions)
    {
        List<AnalysisRegion> candidates = regions
            .Where(region => region.Kind == AnalysisRegionKind.Word)
            .OrderByDescending(region => region.Bounds.Size.X)
            .ThenByDescending(region => region.Bounds.Size.Y)
            .ToList();
        if (candidates.Count < 2)
            return;

        List<AnalysisRegion> survivors = [];
        foreach (AnalysisRegion candidate in candidates)
        {
            int owner = -1;
            for (int i = 0; i < survivors.Count; i++)
            {
                if (WordProposalSwallows(survivors[i].Bounds, candidate.Bounds))
                {
                    owner = i;
                    break;
                }
            }

            if (owner < 0)
            {
                survivors.Add(candidate);
                continue;
            }

            AnalysisRegion parent = survivors[owner];
            survivors[owner] = parent with
            {
                MemberIds = parent.MemberIds
                    .Concat(candidate.MemberIds)
                    .Distinct(StringComparer.Ordinal)
                    .ToArray(),
                Confidence = Math.Max(parent.Confidence, candidate.Confidence)
            };
        }

        regions.RemoveAll(region => region.Kind == AnalysisRegionKind.Word);
        regions.AddRange(survivors.OrderBy(region => region.Bounds.Position.Y).ThenBy(region => region.Bounds.Position.X));
    }

    private static bool WordProposalSwallows(Rect2I wider, Rect2I nested)
    {
        if (wider.Size.X < nested.Size.X || wider == nested)
            return false;

        Rect2I overlap = wider.Grow(1).Intersection(nested);
        if (overlap.Size.X <= 0 || overlap.Size.Y <= 0)
            return false;
        int nestedArea = Math.Max(1, nested.Size.X * nested.Size.Y);
        float coveredNested = overlap.Size.X * overlap.Size.Y / (float)nestedArea;
        float verticalOverlap = overlap.Size.Y / (float)Math.Max(1, nested.Size.Y);
        return coveredNested >= 0.72f && verticalOverlap >= 0.68f;
    }

    private static string GuideSignature(IntakeGuide guide)
    {
        return guide switch
        {
            IntakeRegionGuide region => FormattableString.Invariant($"{region.Id}:{region.Role}:{region.Authority}:{region.Bounds.Position.X:0.###},{region.Bounds.Position.Y:0.###},{region.Bounds.Size.X:0.###},{region.Bounds.Size.Y:0.###}:{region.TextLabelAuthority}:{region.TextLabel}"),
            IntakeGridGuide grid => FormattableString.Invariant($"{grid.Id}:{grid.Topology}:{grid.Authority}:{grid.Origin.X:0.###},{grid.Origin.Y:0.###}:{grid.CellSize.X:0.###},{grid.CellSize.Y:0.###}:{grid.CellCount.X},{grid.CellCount.Y}:{grid.RotationDegrees:0.###}:{grid.Bounds.Position.X:0.###},{grid.Bounds.Position.Y:0.###},{grid.Bounds.Size.X:0.###},{grid.Bounds.Size.Y:0.###}"),
            _ => $"{guide.Id}:{guide.Authority}:{guide.Label}"
        };
    }

    private static BackgroundField BuildBackgroundField(Image image, IReadOnlyList<Rect2I> preferredBackground)
    {
        int columns = Math.Max(1, (image.GetWidth() + BackgroundTileSize - 1) / BackgroundTileSize);
        int rows = Math.Max(1, (image.GetHeight() + BackgroundTileSize - 1) / BackgroundTileSize);
        Color[] tiles = new Color[columns * rows];

        for (int tileY = 0; tileY < rows; tileY++)
        {
            for (int tileX = 0; tileX < columns; tileX++)
            {
                int startX = tileX * BackgroundTileSize;
                int startY = tileY * BackgroundTileSize;
                int endX = Math.Min(image.GetWidth(), startX + BackgroundTileSize);
                int endY = Math.Min(image.GetHeight(), startY + BackgroundTileSize);
                Dictionary<int, ColorAccumulator> buckets = [];

                for (int y = startY; y < endY; y += 2)
                {
                    for (int x = startX; x < endX; x += 2)
                    {
                        Color sample = image.GetPixel(x, y);
                        int key = Quantize(sample);
                        buckets.TryGetValue(key, out ColorAccumulator accumulator);
                        accumulator.Add(sample);
                        buckets[key] = accumulator;
                    }
                }

                // Creator-confirmed background samples win locally once the grid/region workbench supplies them.
                foreach (Rect2I preferred in preferredBackground)
                {
                    Rect2I overlap = preferred.Intersection(new Rect2I(startX, startY, endX - startX, endY - startY));
                    for (int y = overlap.Position.Y; y < overlap.End.Y; y += 2)
                    {
                        for (int x = overlap.Position.X; x < overlap.End.X; x += 2)
                        {
                            Color sample = image.GetPixel(x, y);
                            int key = Quantize(sample);
                            buckets.TryGetValue(key, out ColorAccumulator accumulator);
                            for (int weight = 0; weight < 3; weight++)
                                accumulator.Add(sample);
                            buckets[key] = accumulator;
                        }
                    }
                }

                ColorAccumulator best = buckets.Values.OrderByDescending(bucket => bucket.Count).FirstOrDefault();
                tiles[tileY * columns + tileX] = best.Count > 0 ? best.Average() : Colors.White;
            }
        }

        return new BackgroundField(image.GetWidth(), image.GetHeight(), BackgroundTileSize, tiles);
    }

    private static byte[] BuildInkConfidence(Image image, BackgroundField background, AnalysisGuideHints hints)
    {
        int width = image.GetWidth();
        int height = image.GetHeight();
        byte[] confidence = new byte[width * height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Color pixel = image.GetPixel(x, y);
                Color localBackground = background.At(x, y);
                float colorDistance = ColorDistance(pixel, localBackground);
                float luminanceDistance = Math.Abs(Luminance(pixel) - Luminance(localBackground));
                float chromaDistance = Math.Abs(Chroma(pixel) - Chroma(localBackground));
                float score = colorDistance * 1.20f + luminanceDistance * 1.35f + chromaDistance * 0.25f;

                // This deliberately recognizes medium/light gray type on white as ink.
                // A small neighborhood contrast term retains antialiased edge pixels.
                float neighborhood = NeighborhoodContrast(image, x, y);
                score = Math.Max(score, neighborhood * 1.30f);
                confidence[y * width + x] = (byte)Math.Clamp(Mathf.RoundToInt(score * 510f), 0, 255);
            }
        }

        foreach (Rect2I preferred in hints.PreferForeground)
        {
            Rect2I clipped = preferred.Intersection(new Rect2I(0, 0, width, height));
            for (int y = clipped.Position.Y; y < clipped.End.Y; y++)
                for (int x = clipped.Position.X; x < clipped.End.X; x++)
                    confidence[y * width + x] = Math.Max(confidence[y * width + x], (byte)180);
        }

        return confidence;
    }

    private static byte[] BuildTextCandidateMask(int width, int height, byte[] ink)
    {
        byte[] text = new byte[ink.Length];
        bool[] visited = new bool[ink.Length];
        Queue<int> pending = [];
        List<int> component = [];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int start = y * width + x;
                if (visited[start] || ink[start] < DefiniteInk)
                    continue;

                pending.Clear();
                component.Clear();
                pending.Enqueue(start);
                visited[start] = true;
                int minX = x, minY = y, maxX = x, maxY = y;

                while (pending.Count > 0)
                {
                    int index = pending.Dequeue();
                    component.Add(index);
                    int pointX = index % width;
                    int pointY = index / width;
                    minX = Math.Min(minX, pointX); minY = Math.Min(minY, pointY);
                    maxX = Math.Max(maxX, pointX); maxY = Math.Max(maxY, pointY);

                    for (int dy = -1; dy <= 1; dy++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (dx == 0 && dy == 0)
                                continue;
                            int nextX = pointX + dx;
                            int nextY = pointY + dy;
                            if (nextX < 0 || nextY < 0 || nextX >= width || nextY >= height)
                                continue;
                            int next = nextY * width + nextX;
                            if (visited[next] || ink[next] < DefiniteInk)
                                continue;
                            visited[next] = true;
                            pending.Enqueue(next);
                        }
                    }
                }

                int componentWidth = maxX - minX + 1;
                int componentHeight = maxY - minY + 1;
                int area = componentWidth * componentHeight;
                float density = component.Count / (float)Math.Max(1, area);
                bool thinStructuralRule = IsVeryThinStructuralRule(componentWidth, componentHeight);
                bool textSized = component.Count >= 2
                    && componentWidth <= 80
                    && componentHeight is >= 2 and <= 52
                    && density >= 0.035f
                    && !thinStructuralRule;
                if (!textSized)
                    continue;

                // Keep the component core undilated. Expanding every stroke by
                // one pixel erased the tiny whitespace between words, causing
                // a whole label or sentence to become one collision target.
                // The permissive playable mask already retains antialias ink.
                foreach (int index in component)
                    text[index] = ink[index];
            }
        }

        return text;
    }

    private static byte[] BuildPlayableTextMask(int width, int height, byte[] ink, byte[] componentText)
    {
        byte[] playable = new byte[ink.Length];
        for (int index = 0; index < ink.Length; index++)
        {
            if (ink[index] >= 50)
                playable[index] = ink[index];
        }

        int horizontalLimit = Math.Max(56, width / 22);
        for (int y = 0; y < height; y++)
        {
            int runStart = -1;
            for (int x = 0; x <= width; x++)
            {
                bool active = x < width && playable[y * width + x] > 0;
                if (active && runStart < 0)
                    runStart = x;
                else if (!active && runStart >= 0)
                {
                    if (x - runStart >= horizontalLimit)
                        for (int clearX = runStart; clearX < x; clearX++)
                            playable[y * width + clearX] = 0;
                    runStart = -1;
                }
            }
        }

        int verticalLimit = Math.Max(52, height / 16);
        for (int x = 0; x < width; x++)
        {
            int runStart = -1;
            for (int y = 0; y <= height; y++)
            {
                bool active = y < height && playable[y * width + x] > 0;
                if (active && runStart < 0)
                    runStart = y;
                else if (!active && runStart >= 0)
                {
                    if (y - runStart >= verticalLimit)
                        for (int clearY = runStart; clearY < y; clearY++)
                            playable[clearY * width + x] = 0;
                    runStart = -1;
                }
            }
        }

        // Bounded components restore legitimate compact shapes whose thin
        // strokes fell below the permissive mask without restoring long rules.
        for (int index = 0; index < playable.Length; index++)
            playable[index] = Math.Max(playable[index], componentText[index]);
        return playable;
    }

    private static bool IsVeryThinStructuralRule(int width, int height)
    {
        return (width <= 3 && height >= 24) || (height <= 3 && width >= 24);
    }

    private static List<Band> FindTextBandsInLanes(int width, int height, byte[] ink)
    {
        const int laneWidth = 224;
        List<Band> fragments = [];
        for (int startX = 0; startX < width; startX += laneWidth)
            fragments.AddRange(FindTextBands(width, height, ink, startX, Math.Min(width, startX + laneWidth)));

        List<Band> merged = [];
        foreach (Band fragment in fragments.OrderBy(band => band.StartY).ThenBy(band => band.MinX))
        {
            int match = -1;
            for (int i = 0; i < merged.Count; i++)
            {
                if (BandsBelongToSameLine(merged[i], fragment))
                {
                    match = i;
                    break;
                }
            }

            if (match < 0)
            {
                merged.Add(fragment);
                continue;
            }

            Band existing = merged[match];
            merged[match] = new Band(
                Math.Min(existing.StartY, fragment.StartY),
                Math.Max(existing.EndY, fragment.EndY),
                Math.Min(existing.MinX, fragment.MinX),
                Math.Max(existing.MaxX, fragment.MaxX),
                existing.InkCount + fragment.InkCount);
        }
        return merged;
    }

    private static bool BandsBelongToSameLine(Band left, Band right)
    {
        int overlapY = Math.Max(0, Math.Min(left.EndY, right.EndY) - Math.Max(left.StartY, right.StartY) + 1);
        int smallerHeight = Math.Max(1, Math.Min(left.EndY - left.StartY + 1, right.EndY - right.StartY + 1));
        if (overlapY / (float)smallerHeight < 0.55f)
            return false;
        int horizontalGap = Math.Max(0, Math.Max(left.MinX, right.MinX) - Math.Min(left.MaxX, right.MaxX) - 1);
        return horizontalGap <= 36;
    }

    private static List<Band> FindTextBands(int width, int height, byte[] ink, int scanStartX, int scanEndX)
    {
        List<Band> bands = [];
        int startY = -1;
        int minX = scanEndX;
        int maxX = 0;
        int inkCount = 0;
        int blankRows = 0;

        for (int y = 0; y < height; y++)
        {
            int rowMinX = scanEndX;
            int rowMaxX = 0;
            int rowInk = 0;
            for (int x = scanStartX; x < scanEndX; x++)
            {
                if (ink[y * width + x] < PlayableInk)
                    continue;
                rowInk++;
                rowMinX = Math.Min(rowMinX, x);
                rowMaxX = Math.Max(rowMaxX, x);
            }

            bool isTextRow = rowInk >= 5 && rowMaxX - rowMinX >= 5;
            if (isTextRow)
            {
                // One blank raster row is common between tightly spaced text
                // baselines, but can also occur inside a glyph. Split only
                // after the preceding segment is already text-height; this
                // avoids producing separate upper/lower halves of letters.
                if (startY >= 0 && blankRows == 1 && y - startY - 1 >= 12)
                {
                    AddBand(bands, startY, y - 2, minX, maxX, inkCount);
                    startY = y;
                    minX = rowMinX;
                    maxX = rowMaxX;
                    inkCount = rowInk;
                    blankRows = 0;
                    continue;
                }

                if (startY < 0)
                    startY = y;
                minX = Math.Min(minX, rowMinX);
                maxX = Math.Max(maxX, rowMaxX);
                inkCount += rowInk;
                blankRows = 0;
            }
            else if (startY >= 0 && ++blankRows > 1)
            {
                AddBand(bands, startY, y - blankRows, minX, maxX, inkCount);
                startY = -1;
                minX = scanEndX;
                maxX = 0;
                inkCount = 0;
                blankRows = 0;
            }
        }

        if (startY >= 0)
            AddBand(bands, startY, height - 1, minX, maxX, inkCount);
        return bands;
    }

    private static void AddBand(List<Band> bands, int startY, int endY, int minX, int maxX, int inkCount)
    {
        int height = endY - startY + 1;
        int width = maxX - minX + 1;
        if (height is >= 2 and <= 44 && width >= 3 && inkCount >= 6)
            bands.Add(new Band(startY, endY, minX, maxX, inkCount));
    }

    private static AnalysisRegion[] BuildRuns(
        string snapshotId,
        AnalysisRegionKind kind,
        Band band,
        byte[] ink,
        int imageWidth,
        int gapColumns,
        int maxRunWidth,
        byte minimumInk,
        int minimumColumnPixels)
    {
        List<AnalysisRegion> regions = [];
        int runStart = -1;
        int lastInk = -1;
        int empty = 0;

        for (int x = band.MinX; x <= band.MaxX; x++)
        {
            int columnInk = 0;
            for (int y = band.StartY; y <= band.EndY && columnInk < minimumColumnPixels; y++)
            {
                if (ink[y * imageWidth + x] >= minimumInk)
                    columnInk++;
            }
            bool inkColumn = columnInk >= minimumColumnPixels;

            if (inkColumn)
            {
                if (runStart < 0)
                    runStart = x;
                lastInk = x;
                empty = 0;
            }
            else if (runStart >= 0 && ++empty > gapColumns)
            {
                AddRun(regions, snapshotId, kind, runStart, lastInk, band, ink, imageWidth, maxRunWidth, minimumInk);
                runStart = -1;
                lastInk = -1;
                empty = 0;
            }
        }

        if (runStart >= 0)
            AddRun(regions, snapshotId, kind, runStart, lastInk, band, ink, imageWidth, maxRunWidth, minimumInk);
        if (kind == AnalysisRegionKind.Word)
        {
            MergeNarrowWordFragments(regions, snapshotId, ink, imageWidth);
            SplitWideWordRunsAtWhitespace(regions, snapshotId, band, ink, imageWidth, minimumColumnPixels);
            NormalizeWordRowBounds(regions, snapshotId, band, ink, imageWidth);
        }
        return regions.ToArray();
    }

    private static void NormalizeWordRowBounds(
        List<AnalysisRegion> regions,
        string snapshotId,
        Band band,
        byte[] ink,
        int imageWidth)
    {
        if (regions.Count == 0)
            return;
        Rect2I rowInk = ExactInkBounds(
            band.MinX,
            band.MaxX,
            band.StartY,
            band.EndY,
            ink,
            imageWidth,
            PlayableInk);
        if (rowInk.Size.Y <= 0)
            return;

        for (int i = 0; i < regions.Count; i++)
        {
            Rect2I word = regions[i].Bounds;
            Rect2I aligned = new(word.Position.X, rowInk.Position.Y, word.Size.X, rowInk.Size.Y);
            regions[i] = CreateRegion(
                snapshotId,
                AnalysisRegionKind.Word,
                aligned,
                BuildMaskRuns(aligned, ink, imageWidth),
                regions[i].MemberIds);
        }
    }

    private static void SplitWideWordRunsAtWhitespace(
        List<AnalysisRegion> regions,
        string snapshotId,
        Band band,
        byte[] ink,
        int imageWidth,
        int minimumColumnPixels)
    {
        int suspiciousWidth = Math.Max(96, Mathf.RoundToInt((band.EndY - band.StartY + 1) * 6f));
        int corridorWidth = WordWhitespaceWidth(band);
        List<AnalysisRegion> refined = [];
        foreach (AnalysisRegion region in regions)
        {
            if (region.Bounds.Size.X < suspiciousWidth)
            {
                refined.Add(region);
                continue;
            }

            int width = region.Bounds.Size.X;
            int[] density = new int[width];
            for (int offset = 0; offset < width; offset++)
            {
                int x = region.Bounds.Position.X + offset;
                for (int y = band.StartY; y <= band.EndY; y++)
                {
                    if (ink[y * imageWidth + x] >= DefiniteInk)
                        density[offset]++;
                }
            }

            bool[] separator = new bool[width];
            float maximumAverageInk = Math.Max(1f, minimumColumnPixels * 0.82f);
            for (int start = 1; start + corridorWidth < width; start++)
            {
                int sum = 0;
                for (int offset = 0; offset < corridorWidth; offset++)
                    sum += density[start + offset];
                if (sum / (float)corridorWidth > maximumAverageInk)
                    continue;
                for (int offset = 0; offset < corridorWidth; offset++)
                    separator[start + offset] = true;
            }

            List<AnalysisRegion> pieces = [];
            int pieceStart = region.Bounds.Position.X;
            int offsetIndex = 0;
            while (offsetIndex < width)
            {
                if (!separator[offsetIndex])
                {
                    offsetIndex++;
                    continue;
                }

                int separatorStart = offsetIndex;
                while (offsetIndex < width && separator[offsetIndex])
                    offsetIndex++;
                int pieceEnd = region.Bounds.Position.X + separatorStart - 1;
                if (pieceEnd - pieceStart + 1 >= 3)
                    AddRun(pieces, snapshotId, AnalysisRegionKind.Word, pieceStart, pieceEnd, band, ink, imageWidth, 280, PlayableInk);
                pieceStart = region.Bounds.Position.X + offsetIndex;
            }

            if (region.Bounds.End.X - pieceStart >= 3)
                AddRun(pieces, snapshotId, AnalysisRegionKind.Word, pieceStart, region.Bounds.End.X - 1, band, ink, imageWidth, 280, PlayableInk);

            if (pieces.Count >= 2)
                refined.AddRange(pieces);
            else
                refined.Add(region);
        }

        regions.Clear();
        regions.AddRange(refined);
    }

    private static void MergeNarrowWordFragments(
        List<AnalysisRegion> regions,
        string snapshotId,
        byte[] ink,
        int imageWidth)
    {
        for (int i = 0; i < regions.Count; i++)
        {
            if (regions[i].Bounds.Size.X >= 5)
                continue;

            int neighbor = -1;
            int bestGap = int.MaxValue;
            if (i > 0)
            {
                int gap = regions[i].Bounds.Position.X - regions[i - 1].Bounds.End.X;
                if (gap <= 1)
                {
                    neighbor = i - 1;
                    bestGap = gap;
                }
            }
            if (i + 1 < regions.Count)
            {
                int gap = regions[i + 1].Bounds.Position.X - regions[i].Bounds.End.X;
                if (gap <= 1 && gap < bestGap)
                    neighbor = i + 1;
            }
            if (neighbor < 0)
                continue;

            int first = Math.Min(i, neighbor);
            int second = Math.Max(i, neighbor);
            Rect2I a = regions[first].Bounds;
            Rect2I b = regions[second].Bounds;
            int left = Math.Min(a.Position.X, b.Position.X);
            int top = Math.Min(a.Position.Y, b.Position.Y);
            int right = Math.Max(a.End.X, b.End.X);
            int bottom = Math.Max(a.End.Y, b.End.Y);
            Rect2I merged = new(left, top, right - left, bottom - top);
            regions[first] = CreateRegion(snapshotId, AnalysisRegionKind.Word, merged, BuildMaskRuns(merged, ink, imageWidth), []);
            regions.RemoveAt(second);
            i = Math.Max(-1, first - 1);
        }
    }

    private static void AddRun(
        List<AnalysisRegion> regions,
        string snapshotId,
        AnalysisRegionKind kind,
        int startX,
        int endX,
        Band band,
        byte[] ink,
        int imageWidth,
        int maxRunWidth,
        byte minimumInk)
    {
        int runWidth = endX - startX + 1;
        if (runWidth > maxRunWidth && kind == AnalysisRegionKind.Glyph)
        {
            AddGlyphScalePartitions(regions, snapshotId, startX, endX, band, ink, imageWidth);
            return;
        }
        if (runWidth > maxRunWidth)
            return;
        Rect2I bounds = ExactInkBounds(startX, endX, band.StartY, band.EndY, ink, imageWidth, minimumInk);
        if (bounds.Size.X <= 0 || bounds.Size.Y <= 0)
            return;
        if (kind == AnalysisRegionKind.Word && bounds.Size.X < 3)
            return;
        PixelRun[] mask = BuildMaskRuns(bounds, ink, imageWidth);
        regions.Add(CreateRegion(snapshotId, kind, bounds, mask, []));
    }

    private static void AddGlyphScalePartitions(
        List<AnalysisRegion> regions,
        string snapshotId,
        int startX,
        int endX,
        Band band,
        byte[] ink,
        int imageWidth)
    {
        int bandHeight = band.EndY - band.StartY + 1;
        int targetWidth = Math.Clamp(Mathf.RoundToInt(bandHeight * 0.62f), 4, 18);
        int partitionStart = startX;
        while (partitionStart <= endX)
        {
            int idealEnd = Math.Min(endX, partitionStart + targetWidth - 1);
            int partitionEnd = idealEnd;
            if (idealEnd < endX)
            {
                int searchRadius = Math.Max(2, targetWidth / 2);
                int searchStart = Math.Max(partitionStart + 2, idealEnd - searchRadius);
                int searchEnd = Math.Min(endX - 1, idealEnd + searchRadius);
                int bestInk = int.MaxValue;
                int bestDistance = int.MaxValue;
                for (int candidate = searchStart; candidate <= searchEnd; candidate++)
                {
                    int columnInk = 0;
                    for (int y = band.StartY; y <= band.EndY; y++)
                    {
                        if (ink[y * imageWidth + candidate] >= 42)
                            columnInk++;
                    }
                    int distance = Math.Abs(candidate - idealEnd);
                    if (columnInk < bestInk || columnInk == bestInk && distance < bestDistance)
                    {
                        bestInk = columnInk;
                        bestDistance = distance;
                        partitionEnd = candidate;
                    }
                }
            }
            Rect2I bounds = ExactInkBounds(partitionStart, partitionEnd, band.StartY, band.EndY, ink, imageWidth, DefiniteInk);
            if (bounds.Size.X <= 0 || bounds.Size.Y <= 0)
            {
                partitionStart = partitionEnd + 1;
                continue;
            }
            PixelRun[] mask = BuildMaskRuns(bounds, ink, imageWidth);
            regions.Add(CreateRegion(snapshotId, AnalysisRegionKind.Glyph, bounds, mask, []));
            partitionStart = partitionEnd + 1;
        }
    }

    private static Rect2I ExactInkBounds(int startX, int endX, int startY, int endY, byte[] ink, int width, byte minimumInk)
    {
        int minX = endX + 1;
        int minY = endY + 1;
        int maxX = startX - 1;
        int maxY = startY - 1;
        for (int y = startY; y <= endY; y++)
        {
            for (int x = startX; x <= endX; x++)
            {
                if (ink[y * width + x] < minimumInk)
                    continue;
                minX = Math.Min(minX, x);
                minY = Math.Min(minY, y);
                maxX = Math.Max(maxX, x);
                maxY = Math.Max(maxY, y);
            }
        }
        return maxX < minX ? new Rect2I() : new Rect2I(minX, minY, maxX - minX + 1, maxY - minY + 1);
    }

    private static PixelRun[] BuildMaskRuns(Rect2I bounds, byte[] ink, int imageWidth)
    {
        List<PixelRun> runs = [];
        for (int y = bounds.Position.Y; y < bounds.End.Y; y++)
        {
            int start = -1;
            for (int x = bounds.Position.X; x <= bounds.End.X; x++)
            {
                bool isInk = x < bounds.End.X && ink[y * imageWidth + x] >= PlayableInk;
                if (isInk && start < 0)
                    start = x;
                else if (!isInk && start >= 0)
                {
                    runs.Add(new PixelRun(y, start, x - start));
                    start = -1;
                }
            }
        }
        return runs.ToArray();
    }

    private static AnalysisRegion CreateRegion(
        string snapshotId,
        AnalysisRegionKind kind,
        Rect2I bounds,
        PixelRun[] runs,
        string[] members)
    {
        string identity = $"{snapshotId}|{kind}|{bounds.Position.X},{bounds.Position.Y},{bounds.Size.X},{bounds.Size.Y}";
        string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity))).ToLowerInvariant();
        float confidence = runs.Length == 0 ? 0.8f : Math.Clamp(runs.Sum(run => run.Length) / (float)Math.Max(1, bounds.Size.X * bounds.Size.Y), 0.25f, 1f);
        return new AnalysisRegion($"region-{hash[..16]}", kind, bounds, runs, members, confidence);
    }

    private static IEnumerable<AnalysisRegion> BuildParagraphs(string snapshotId, IReadOnlyList<AnalysisRegion> lines)
    {
        if (lines.Count == 0)
            yield break;

        List<AnalysisRegion> ordered = lines.OrderBy(line => line.Bounds.Position.Y).ThenBy(line => line.Bounds.Position.X).ToList();
        List<AnalysisRegion> group = [];
        foreach (AnalysisRegion line in ordered)
        {
            if (group.Count > 0 && !BelongsToParagraph(group[^1].Bounds, line.Bounds))
            {
                yield return CreateParagraph(snapshotId, group);
                group.Clear();
            }
            group.Add(line);
        }
        if (group.Count > 0)
            yield return CreateParagraph(snapshotId, group);
    }

    private static bool BelongsToParagraph(Rect2I previous, Rect2I next)
    {
        int verticalGap = next.Position.Y - previous.End.Y;
        int tolerance = Math.Max(8, Mathf.RoundToInt(Math.Max(previous.Size.Y, next.Size.Y) * 1.45f));
        if (verticalGap > tolerance)
            return false;

        int overlap = Math.Max(0, Math.Min(previous.End.X, next.End.X) - Math.Max(previous.Position.X, next.Position.X));
        float overlapRatio = overlap / (float)Math.Max(1, Math.Min(previous.Size.X, next.Size.X));
        int leftDifference = Math.Abs(previous.Position.X - next.Position.X);
        return overlapRatio >= 0.12f || leftDifference <= Math.Max(18, Math.Min(previous.Size.X, next.Size.X) / 3);
    }

    private static AnalysisRegion CreateParagraph(string snapshotId, IReadOnlyList<AnalysisRegion> lines)
    {
        int minX = lines.Min(line => line.Bounds.Position.X);
        int minY = lines.Min(line => line.Bounds.Position.Y);
        int maxX = lines.Max(line => line.Bounds.End.X);
        int maxY = lines.Max(line => line.Bounds.End.Y);
        Rect2I bounds = new(minX, minY, maxX - minX, maxY - minY);
        PixelRun[] runs = lines.SelectMany(line => line.InkRuns).ToArray();
        return CreateRegion(snapshotId, AnalysisRegionKind.Paragraph, bounds, runs, lines.Select(line => line.Id).ToArray());
    }

    private static IEnumerable<AnalysisRegion> FindColorObjects(string snapshotId, Image image, BackgroundField background)
    {
        int width = image.GetWidth();
        int height = image.GetHeight();
        bool[,] visited = new bool[width, height];
        for (int y = 0; y < height; y += 2)
        {
            for (int x = 0; x < width; x += 2)
            {
                if (visited[x, y] || !IsColorObjectPixel(image.GetPixel(x, y), background.At(x, y)))
                    continue;
                Queue<Vector2I> pending = [];
                pending.Enqueue(new Vector2I(x, y));
                visited[x, y] = true;
                int minX = x, minY = y, maxX = x, maxY = y, samples = 0;
                while (pending.Count > 0 && samples < 20_000)
                {
                    Vector2I point = pending.Dequeue();
                    samples++;
                    minX = Math.Min(minX, point.X); minY = Math.Min(minY, point.Y);
                    maxX = Math.Max(maxX, point.X); maxY = Math.Max(maxY, point.Y);
                    foreach (Vector2I direction in new[] { Vector2I.Left * 2, Vector2I.Right * 2, Vector2I.Up * 2, Vector2I.Down * 2 })
                    {
                        Vector2I next = point + direction;
                        if (next.X < 0 || next.Y < 0 || next.X >= width || next.Y >= height || visited[next.X, next.Y])
                            continue;
                        if (!IsColorObjectPixel(image.GetPixel(next.X, next.Y), background.At(next.X, next.Y)))
                            continue;
                        visited[next.X, next.Y] = true;
                        pending.Enqueue(next);
                    }
                }
                Rect2I bounds = new(minX, minY, maxX - minX + 2, maxY - minY + 2);
                if (bounds.Size.X is >= 8 and <= 300 && bounds.Size.Y is >= 7 and <= 280)
                    yield return CreateRegion(snapshotId, AnalysisRegionKind.BonusAnchor, bounds, [], []);
            }
        }
    }

    private static IEnumerable<AnalysisRegion> FindStructuralUiObjects(string snapshotId, int width, int height, byte[] ink)
    {
        bool[] visited = new bool[ink.Length];
        Queue<int> pending = [];
        List<int> component = [];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int start = y * width + x;
                if (visited[start] || ink[start] < 88)
                    continue;
                pending.Clear();
                component.Clear();
                pending.Enqueue(start);
                visited[start] = true;
                int minX = x, minY = y, maxX = x, maxY = y;
                while (pending.Count > 0 && component.Count < 60_000)
                {
                    int index = pending.Dequeue();
                    component.Add(index);
                    int pointX = index % width;
                    int pointY = index / width;
                    minX = Math.Min(minX, pointX); minY = Math.Min(minY, pointY);
                    maxX = Math.Max(maxX, pointX); maxY = Math.Max(maxY, pointY);
                    foreach ((int dx, int dy) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
                    {
                        int nextX = pointX + dx;
                        int nextY = pointY + dy;
                        if (nextX < 0 || nextY < 0 || nextX >= width || nextY >= height)
                            continue;
                        int next = nextY * width + nextX;
                        if (visited[next] || ink[next] < 88)
                            continue;
                        visited[next] = true;
                        pending.Enqueue(next);
                    }
                }

                Rect2I bounds = new(minX, minY, maxX - minX + 1, maxY - minY + 1);
                float aspect = Math.Max(bounds.Size.X, bounds.Size.Y) / (float)Math.Max(1, Math.Min(bounds.Size.X, bounds.Size.Y));
                int area = bounds.Size.X * bounds.Size.Y;
                bool controlShape =
                    (bounds.Size.X is >= 4 and <= 34 && bounds.Size.Y is >= 24 and <= 360 && aspect >= 3f)
                    || (bounds.Size.Y is >= 4 and <= 28 && bounds.Size.X is >= 24 and <= 360 && aspect >= 3f)
                    || (bounds.Size.X is >= 18 and <= 220 && bounds.Size.Y is >= 12 and <= 220 && area >= 700);
                if (!controlShape)
                    continue;
                PixelRun[] runs = BuildMaskRuns(bounds, ink, width);
                yield return CreateRegion(snapshotId, AnalysisRegionKind.UiObject, bounds, runs, []);
            }
        }
    }

    private static bool IsColorObjectPixel(Color pixel, Color background)
        => pixel.A >= 0.5f && Chroma(pixel) > 0.16f && ColorDistance(pixel, background) > 0.11f;

    private static int WordColumnInk(Band band)
    {
        int height = band.EndY - band.StartY + 1;
        // Display headings contain tall curves and diagonals with perfectly
        // legitimate thin columns. Scaling the requirement upward split those
        // glyphs; keep their core threshold at the body-text floor and let the
        // whitespace corridor pass divide genuinely wide phrases afterward.
        return height >= 24 ? 4 : Math.Clamp(Mathf.RoundToInt(height * 0.21f), 4, 6);
    }
    // Bridge only letter-scale whitespace. Large and bold fonts commonly have
    // one to four completely blank raster columns inside a word; treating any
    // blank column as a word boundary turns headings into letter fragments.
    // Real word spaces scale more quickly with text height, so this restrained
    // tolerance remains well below the earlier phrase-merging threshold.
    private static int WordGap(Band band)
        => Math.Clamp(Mathf.RoundToInt((band.EndY - band.StartY + 1) * 0.12f), 1, 4);
    private static int WordWhitespaceWidth(Band band) => Math.Clamp(Mathf.RoundToInt((band.EndY - band.StartY + 1) * 0.13f), 2, 4);
    private static float NeighborhoodContrast(Image image, int x, int y)
    {
        Color pixel = image.GetPixel(x, y);
        float strongest = 0f;
        foreach ((int dx, int dy) in new[] { (-3, 0), (3, 0), (0, -3), (0, 3), (-2, -2), (2, 2) })
        {
            int sx = Math.Clamp(x + dx, 0, image.GetWidth() - 1);
            int sy = Math.Clamp(y + dy, 0, image.GetHeight() - 1);
            strongest = Math.Max(strongest, ColorDistance(pixel, image.GetPixel(sx, sy)));
        }
        return strongest;
    }

    private static int Quantize(Color color)
    {
        int r = Math.Clamp(Mathf.RoundToInt(color.R * 31f), 0, 31);
        int g = Math.Clamp(Mathf.RoundToInt(color.G * 31f), 0, 31);
        int b = Math.Clamp(Mathf.RoundToInt(color.B * 31f), 0, 31);
        return (r << 10) | (g << 5) | b;
    }

    private static float ColorDistance(Color a, Color b)
        => (Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B)) / 3f;
    private static float Luminance(Color color) => color.R * 0.2126f + color.G * 0.7152f + color.B * 0.0722f;
    private static float Chroma(Color color) => Math.Max(color.R, Math.Max(color.G, color.B)) - Math.Min(color.R, Math.Min(color.G, color.B));

    private readonly record struct Band(int StartY, int EndY, int MinX, int MaxX, int InkCount);
    private struct ColorAccumulator
    {
        private float _r, _g, _b, _a;
        public int Count { get; private set; }
        public void Add(Color color) { _r += color.R; _g += color.G; _b += color.B; _a += color.A; Count++; }
        public readonly Color Average() => Count == 0 ? Colors.White : new Color(_r / Count, _g / Count, _b / Count, _a / Count);
    }
}
