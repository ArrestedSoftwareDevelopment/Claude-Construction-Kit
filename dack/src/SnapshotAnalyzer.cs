using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Dack;

public static class SnapshotAnalyzer
{
    public const string AlgorithmVersion = "snapshot-regions-1";
    private const int BackgroundTileSize = 32;
    private const byte DefiniteInk = 104;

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
        byte[] textInk = BuildTextCandidateMask(nativeImage.GetWidth(), nativeImage.GetHeight(), ink);
        List<Band> bands = FindTextBands(nativeImage.GetWidth(), nativeImage.GetHeight(), textInk);
        List<AnalysisRegion> regions = [];

        foreach (Band band in bands)
        {
            AnalysisRegion[] glyphs = BuildRuns(baseline.Id, AnalysisRegionKind.Glyph, band, textInk, nativeImage.GetWidth(), 1, 52);
            AnalysisRegion[] words = BuildRuns(baseline.Id, AnalysisRegionKind.Word, band, textInk, nativeImage.GetWidth(), WordGap(band), 280);
            regions.AddRange(glyphs);
            regions.AddRange(words);

            Rect2I lineBounds = ExactInkBounds(band.MinX, band.MaxX, band.StartY, band.EndY, textInk, nativeImage.GetWidth());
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

        regions.AddRange(BuildParagraphs(baseline.Id, regions.Where(region => region.Kind == AnalysisRegionKind.Line).ToArray()));

        AnalysisRegion[] colorObjects = FindColorObjects(baseline.Id, nativeImage, background).ToArray();
        regions.AddRange(colorObjects);
        foreach (AnalysisRegion colorObject in colorObjects)
        {
            int area = colorObject.Bounds.Size.X * colorObject.Bounds.Size.Y;
            if (area >= 480 && colorObject.Bounds.Size.X >= 20 && colorObject.Bounds.Size.Y >= 12)
                regions.Add(CreateRegion(baseline.Id, AnalysisRegionKind.VisualElement, colorObject.Bounds, colorObject.InkRuns, [colorObject.Id]));
        }
        foreach (Rect2I forced in hints.ForceObjectRegions)
        {
            Rect2I clipped = forced.Intersection(new Rect2I(Vector2I.Zero, baseline.PixelSize));
            if (clipped.Size.X > 0 && clipped.Size.Y > 0)
                regions.Add(CreateRegion(baseline.Id, AnalysisRegionKind.UiObject, clipped, BuildMaskRuns(clipped, ink, nativeImage.GetWidth()), []));
        }

        string recipeSignature = string.Join('|', recipe.Guides.Where(guide => guide.Accepted).Select(guide => guide.Id));
        string revisionHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            $"{baseline.ContentHash}|{AlgorithmVersion}|{recipe.Version}|{recipeSignature}"))).ToLowerInvariant();
        return new AnalysisRevision(
            $"analysis-{revisionHash[..16]}",
            baseline.Id,
            AlgorithmVersion,
            background,
            ink,
            regions,
            recipe.Guides.Where(guide => guide.Accepted).Select(guide => guide.Id).ToArray());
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
                bool textSized = component.Count >= 2
                    && componentWidth <= 80
                    && componentHeight is >= 2 and <= 52
                    && density >= 0.035f;
                if (!textSized)
                    continue;

                foreach (int index in component)
                {
                    int pointX = index % width;
                    int pointY = index / width;
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int neighborX = pointX + dx;
                            int neighborY = pointY + dy;
                            if (neighborX < 0 || neighborY < 0 || neighborX >= width || neighborY >= height)
                                continue;
                            int neighbor = neighborY * width + neighborX;
                            if (ink[neighbor] >= 42)
                                text[neighbor] = ink[neighbor];
                        }
                    }
                }
            }
        }

        return text;
    }

    private static List<Band> FindTextBands(int width, int height, byte[] ink)
    {
        List<Band> bands = [];
        int startY = -1;
        int minX = width;
        int maxX = 0;
        int inkCount = 0;
        int blankRows = 0;

        for (int y = 0; y < height; y++)
        {
            int rowMinX = width;
            int rowMaxX = 0;
            int rowInk = 0;
            for (int x = 0; x < width; x++)
            {
                if (ink[y * width + x] < DefiniteInk)
                    continue;
                rowInk++;
                rowMinX = Math.Min(rowMinX, x);
                rowMaxX = Math.Max(rowMaxX, x);
            }

            bool isTextRow = rowInk >= 5 && rowMaxX - rowMinX >= 5;
            if (isTextRow)
            {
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
                minX = width;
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
        int maxRunWidth)
    {
        List<AnalysisRegion> regions = [];
        int runStart = -1;
        int lastInk = -1;
        int empty = 0;

        for (int x = band.MinX; x <= band.MaxX; x++)
        {
            bool inkColumn = false;
            for (int y = band.StartY; y <= band.EndY && !inkColumn; y++)
                inkColumn = ink[y * imageWidth + x] >= DefiniteInk;

            if (inkColumn)
            {
                if (runStart < 0)
                    runStart = x;
                lastInk = x;
                empty = 0;
            }
            else if (runStart >= 0 && ++empty > gapColumns)
            {
                AddRun(regions, snapshotId, kind, runStart, lastInk, band, ink, imageWidth, maxRunWidth);
                runStart = -1;
                lastInk = -1;
                empty = 0;
            }
        }

        if (runStart >= 0)
            AddRun(regions, snapshotId, kind, runStart, lastInk, band, ink, imageWidth, maxRunWidth);
        return regions.ToArray();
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
        int maxRunWidth)
    {
        if (endX - startX + 1 > maxRunWidth)
            return;
        Rect2I bounds = ExactInkBounds(startX, endX, band.StartY, band.EndY, ink, imageWidth);
        if (bounds.Size.X <= 0 || bounds.Size.Y <= 0)
            return;
        PixelRun[] mask = BuildMaskRuns(bounds, ink, imageWidth);
        regions.Add(CreateRegion(snapshotId, kind, bounds, mask, []));
    }

    private static Rect2I ExactInkBounds(int startX, int endX, int startY, int endY, byte[] ink, int width)
    {
        int minX = endX + 1;
        int minY = endY + 1;
        int maxX = startX - 1;
        int maxY = startY - 1;
        for (int y = startY; y <= endY; y++)
        {
            for (int x = startX; x <= endX; x++)
            {
                if (ink[y * width + x] < DefiniteInk)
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
                bool isInk = x < bounds.End.X && ink[y * imageWidth + x] >= 58;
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

    private static bool IsColorObjectPixel(Color pixel, Color background)
        => pixel.A >= 0.5f && Chroma(pixel) > 0.16f && ColorDistance(pixel, background) > 0.11f;

    private static int WordGap(Band band) => Math.Clamp(Mathf.RoundToInt((band.EndY - band.StartY + 1) * 0.28f), 2, 7);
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
