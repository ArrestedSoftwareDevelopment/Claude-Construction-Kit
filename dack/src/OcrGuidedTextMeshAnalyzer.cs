using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Dack;

public static class OcrGuidedTextMeshAnalyzer
{
    public const string AlgorithmVersion = "ocr-mesh-1";
    private const byte SupportedInk = 44;
    private const float MinimumOccupancy = 0.006f;
    private static readonly IOcrLayoutProvider Provider = new TesseractLayoutProvider();
    private static readonly Dictionary<string, OcrLayoutRevision> LayoutCache = [];
    private static readonly object CacheLock = new();

    public static TextMeshRevision? TryAnalyze(
        SnapshotBaseline baseline,
        Image nativeImage,
        byte[] inkConfidence,
        IntakeRecipe recipe,
        out string status)
    {
        Rect2I imageBounds = new(Vector2I.Zero, baseline.PixelSize);
        Rect2I applicationBoundary = ResolveApplicationBoundary(recipe, imageBounds);
        IntakeRegionGuide[] confirmed = recipe.Guides
            .OfType<IntakeRegionGuide>()
            .Where(guide => guide.Accepted
                && guide.Authority == IntakeGuideAuthority.CreatorConfirmed
                && string.Equals(guide.Role, "word", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        if (confirmed.Length > 0)
        {
            List<TextMeshWord> manual = [];
            for (int i = 0; i < confirmed.Length; i++)
            {
                Rect2I bounds = ToNative(confirmed[i].Bounds).Intersection(applicationBoundary);
                TextMeshWord? word = BuildSupportedWord(
                    baseline.Id,
                    bounds,
                    $"creator-line-{bounds.Position.Y}",
                    i,
                    confirmed[i].TextLabel,
                    confirmed[i].TextLabelAuthority,
                    0f,
                    inkConfidence,
                    baseline.PixelSize.X);
                if (word is not null)
                    manual.Add(word);
            }
            TextMeshValidation validation = Validate(manual);
            status = validation.IsValid
                ? $"Creator mesh accepted {manual.Count} pixel-supported words."
                : string.Join(" ", validation.Errors);
            return new TextMeshRevision(AlgorithmVersion, applicationBoundary, manual, validation, "creator");
        }

        string cacheKey = $"{baseline.ContentHash}:{applicationBoundary.Position.X},{applicationBoundary.Position.Y},{applicationBoundary.Size.X},{applicationBoundary.Size.Y}:{recipe.OcrProfile}";
        OcrLayoutRevision? layout;
        lock (CacheLock)
            LayoutCache.TryGetValue(cacheKey, out layout);
        layout ??= TryLoadLayoutCache(baseline, applicationBoundary, recipe.OcrProfile);
        if (layout is null)
        {
            if (!Provider.TryRead(nativeImage, applicationBoundary, OcrLayoutRequest.Primary, out layout, out status) || layout is null)
                return null;

            if (recipe.OcrProfile != OcrImportProfile.Fast)
            {
                IReadOnlyList<Rect2I> recoveryRegions = FindRecoveryRegions(
                    applicationBoundary,
                    layout.Words,
                    inkConfidence,
                    baseline.PixelSize,
                    recipe.OcrProfile);
                List<OcrLayoutWord> combined = layout.Words.ToList();
                int nextOrder = combined.Select(word => word.ReadingOrder).DefaultIfEmpty(-1).Max() + 1;
                int recovered = 0;
                for (int i = 0; i < recoveryRegions.Count; i++)
                {
                    if (!Provider.TryRead(
                            nativeImage,
                            recoveryRegions[i],
                            OcrLayoutRequest.Recovery($"recovery-{i + 1}"),
                            out OcrLayoutRevision? recovery,
                            out _)
                        || recovery is null)
                        continue;

                    foreach (OcrLayoutWord word in recovery.Words)
                    {
                        // Balanced recovery adds genuinely uncovered content.
                        // It may not replace a native-pass word merely because
                        // preprocessing assigned a different box or confidence.
                        if (layout.Words.Any(primary => PositiveAreaOverlap(primary.Bounds, word.Bounds)))
                            continue;
                        combined.Add(word with { ReadingOrder = nextOrder++ });
                        recovered++;
                    }
                }
                layout = layout with
                {
                    Provider = recovered > 0 ? $"{layout.Provider}+selective-high-contrast" : layout.Provider,
                    Words = combined
                };
                status += $" {recipe.OcrProfile} recovery inspected {recoveryRegions.Count} regions and proposed {recovered} additional words.";
            }
            lock (CacheLock)
                LayoutCache[cacheKey] = layout;
            SaveLayoutCache(baseline, layout, recipe.OcrProfile);
        }
        else
        {
            status = $"Reused cached {layout.Provider} layout with {layout.Words.Count} proposals.";
        }

        List<TextMeshWord> candidates = [];
        foreach (OcrLayoutWord proposal in layout.Words.OrderBy(word => word.ReadingOrder))
        {
            Rect2I proposed = proposal.Bounds.Intersection(applicationBoundary);
            TextMeshWord? word = BuildSupportedWord(
                baseline.Id,
                proposed,
                proposal.LineId,
                proposal.ReadingOrder,
                proposal.Text,
                WordLabelAuthority.Ocr,
                proposal.Confidence,
                inkConfidence,
                baseline.PixelSize.X);
            if (word is not null)
                candidates.Add(word);
        }

        List<TextMeshWord> normalized = RemoveOverlaps(candidates);
        TextMeshValidation result = Validate(normalized);
        status += $" Pixel validation admitted {normalized.Count}; rejected {layout.Words.Count - normalized.Count}.";
        return new TextMeshRevision(AlgorithmVersion, applicationBoundary, normalized, result, layout.Provider);
    }

    private static OcrLayoutRevision? TryLoadLayoutCache(
        SnapshotBaseline baseline,
        Rect2I boundary,
        OcrImportProfile profile)
    {
        string path = LayoutCachePath(baseline, boundary, profile);
        if (!File.Exists(path))
            return null;
        try
        {
            string[] lines = File.ReadAllLines(path);
            if (lines.Length == 0 || lines[0] != "DACK-OCR-LAYOUT-2")
                return null;
            List<OcrLayoutWord> words = [];
            foreach (string line in lines.Skip(1))
            {
                string[] fields = line.Split('\t');
                if (fields.Length != 10
                    || !int.TryParse(fields[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int order)
                    || !int.TryParse(fields[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int x)
                    || !int.TryParse(fields[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out int y)
                    || !int.TryParse(fields[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out int width)
                    || !int.TryParse(fields[7], NumberStyles.Integer, CultureInfo.InvariantCulture, out int height)
                    || !float.TryParse(fields[8], NumberStyles.Float, CultureInfo.InvariantCulture, out float confidence))
                    return null;
                string text = Encoding.UTF8.GetString(Convert.FromBase64String(fields[9]));
                words.Add(new OcrLayoutWord(fields[0], fields[1], order, new Rect2I(x, y, width, height), text, confidence));
            }
            OcrLayoutRevision layout = new("tesseract-cli-cache", "5.x", "eng", boundary, words);
            string key = $"{baseline.ContentHash}:{boundary.Position.X},{boundary.Position.Y},{boundary.Size.X},{boundary.Size.Y}:{profile}";
            lock (CacheLock)
                LayoutCache[key] = layout;
            return layout;
        }
        catch (Exception exception) when (exception is IOException or FormatException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static void SaveLayoutCache(
        SnapshotBaseline baseline,
        OcrLayoutRevision layout,
        OcrImportProfile profile)
    {
        try
        {
            string path = LayoutCachePath(baseline, layout.ApplicationBoundary, profile);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            List<string> lines = ["DACK-OCR-LAYOUT-2"];
            lines.AddRange(layout.Words.Select(word => string.Join('\t',
                word.ProposalId,
                word.LineId,
                word.ReadingOrder.ToString(CultureInfo.InvariantCulture),
                word.Bounds.Position.X.ToString(CultureInfo.InvariantCulture),
                word.Bounds.Position.Y.ToString(CultureInfo.InvariantCulture),
                word.Bounds.Size.X.ToString(CultureInfo.InvariantCulture),
                word.Bounds.Size.Y.ToString(CultureInfo.InvariantCulture),
                word.Confidence.ToString("R", CultureInfo.InvariantCulture),
                Convert.ToBase64String(Encoding.UTF8.GetBytes(word.Text))
            )));
            // ProposalId and LineId occupy two fields; insert a reserved provider field
            // so cache rows remain forwards-extensible without changing the header.
            for (int i = 1; i < lines.Count; i++)
            {
                string[] fields = lines[i].Split('\t');
                lines[i] = string.Join('\t', fields[0], fields[1], "word", fields[2], fields[3], fields[4], fields[5], fields[6], fields[7], fields[8]);
            }
            File.WriteAllLines(path, lines);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Derived cache failure never blocks import.
        }
    }

    private static string LayoutCachePath(
        SnapshotBaseline baseline,
        Rect2I boundary,
        OcrImportProfile profile)
    {
        string root = ProjectSettings.GlobalizePath("res://.godot/ocr-layout-cache");
        string name = $"{baseline.ContentHash[..16]}-{boundary.Position.X}-{boundary.Position.Y}-{boundary.Size.X}-{boundary.Size.Y}-{profile.ToString().ToLowerInvariant()}.tsv";
        return Path.Combine(root, name);
    }

    private static IReadOnlyList<Rect2I> FindRecoveryRegions(
        Rect2I boundary,
        IReadOnlyList<OcrLayoutWord> primaryWords,
        byte[] ink,
        Vector2I imageSize,
        OcrImportProfile profile)
    {
        int tileWidth = profile == OcrImportProfile.Thorough ? 320 : 480;
        int tileHeight = profile == OcrImportProfile.Thorough ? 180 : 240;
        int maximumRegions = profile == OcrImportProfile.Thorough ? 10 : 4;
        bool[] covered = new bool[imageSize.X * imageSize.Y];

        foreach (OcrLayoutWord word in primaryWords)
        {
            Rect2I bounds = word.Bounds.Grow(2).Intersection(boundary);
            for (int y = bounds.Position.Y; y < bounds.End.Y; y++)
            for (int x = bounds.Position.X; x < bounds.End.X; x++)
                covered[y * imageSize.X + x] = true;
        }

        List<(Rect2I Bounds, int Score)> candidates = [];
        for (int top = boundary.Position.Y; top < boundary.End.Y; top += tileHeight)
        for (int left = boundary.Position.X; left < boundary.End.X; left += tileWidth)
        {
            Rect2I tile = new(
                left,
                top,
                Math.Min(tileWidth, boundary.End.X - left),
                Math.Min(tileHeight, boundary.End.Y - top));
            int supportedInk = 0;
            int uncoveredInk = 0;
            for (int y = tile.Position.Y; y < tile.End.Y; y++)
            for (int x = tile.Position.X; x < tile.End.X; x++)
            {
                int index = y * imageSize.X + x;
                if (ink[index] < SupportedInk)
                    continue;
                supportedInk++;
                if (!covered[index])
                    uncoveredInk++;
            }

            if (uncoveredInk < 18 || supportedInk == 0)
                continue;
            float uncoveredShare = uncoveredInk / (float)supportedInk;
            if (uncoveredShare < 0.012f && uncoveredInk < 80)
                continue;
            candidates.Add((tile, uncoveredInk));
        }

        return candidates
            .OrderByDescending(candidate => candidate.Score)
            .ThenBy(candidate => candidate.Bounds.Position.Y)
            .ThenBy(candidate => candidate.Bounds.Position.X)
            .Take(maximumRegions)
            .Select(candidate => candidate.Bounds.Grow(16).Intersection(boundary))
            .ToArray();
    }

    private static TextMeshWord? BuildSupportedWord(
        string snapshotId,
        Rect2I bounds,
        string lineId,
        int readingOrder,
        string label,
        WordLabelAuthority authority,
        float ocrConfidence,
        byte[] ink,
        int imageWidth)
    {
        if (bounds.Size.X < 2 || bounds.Size.Y < 2)
            return null;
        int inkPixels = 0;
        int minX = bounds.End.X;
        int minY = bounds.End.Y;
        int maxX = bounds.Position.X - 1;
        int maxY = bounds.Position.Y - 1;
        List<PixelRun> runs = [];
        for (int y = bounds.Position.Y; y < bounds.End.Y; y++)
        {
            int runStart = -1;
            for (int x = bounds.Position.X; x <= bounds.End.X; x++)
            {
                bool supported = x < bounds.End.X && ink[y * imageWidth + x] >= SupportedInk;
                if (supported)
                {
                    inkPixels++;
                    minX = Math.Min(minX, x);
                    minY = Math.Min(minY, y);
                    maxX = Math.Max(maxX, x);
                    maxY = Math.Max(maxY, y);
                    if (runStart < 0)
                        runStart = x;
                }
                else if (runStart >= 0)
                {
                    runs.Add(new PixelRun(y, runStart, x - runStart));
                    runStart = -1;
                }
            }
        }
        int area = Math.Max(1, bounds.Size.X * bounds.Size.Y);
        float occupancy = inkPixels / (float)area;
        if (inkPixels < 2 || occupancy < MinimumOccupancy || maxX < minX || maxY < minY)
            return null;

        Rect2I inkBounds = new(minX, minY, maxX - minX + 1, maxY - minY + 1);
        string identity = $"{snapshotId}|{lineId}|{readingOrder}|{bounds.Position.X},{bounds.Position.Y},{bounds.Size.X},{bounds.Size.Y}";
        string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity))).ToLowerInvariant();
        return new TextMeshWord(
            $"word-{hash[..16]}",
            lineId,
            readingOrder,
            bounds,
            inkBounds,
            runs.ToArray(),
            label,
            authority,
            ocrConfidence,
            occupancy);
    }

    private static List<TextMeshWord> RemoveOverlaps(IEnumerable<TextMeshWord> source)
    {
        List<TextMeshWord> accepted = [];
        foreach (TextMeshWord candidate in source
            .OrderByDescending(word => word.LabelAuthority == WordLabelAuthority.CreatorCorrected)
            .ThenByDescending(word => word.OcrConfidence)
            .ThenByDescending(word => word.InkOccupancy)
            .ThenBy(word => word.ReadingOrder))
        {
            if (accepted.Any(existing => PositiveAreaOverlap(existing.CellBounds, candidate.CellBounds)))
                continue;
            accepted.Add(candidate);
        }
        return accepted.OrderBy(word => word.ReadingOrder).ToList();
    }

    private static TextMeshValidation Validate(IReadOnlyList<TextMeshWord> words)
    {
        int overlaps = 0;
        int blanks = 0;
        for (int i = 0; i < words.Count; i++)
        {
            if (words[i].InkRuns.Length == 0 || words[i].InkOccupancy <= 0f)
                blanks++;
            for (int j = i + 1; j < words.Count; j++)
                if (PositiveAreaOverlap(words[i].CellBounds, words[j].CellBounds))
                    overlaps++;
        }
        List<string> errors = [];
        if (overlaps > 0)
            errors.Add($"The word mesh contains {overlaps} overlapping faces.");
        if (blanks > 0)
            errors.Add($"The word mesh contains {blanks} blank objects.");
        return new TextMeshValidation(errors.Count == 0, overlaps, blanks, errors.ToArray());
    }

    private static bool PositiveAreaOverlap(Rect2I a, Rect2I b)
    {
        Rect2I overlap = a.Intersection(b);
        return overlap.Size.X > 0 && overlap.Size.Y > 0;
    }

    private static Rect2I ResolveApplicationBoundary(IntakeRecipe recipe, Rect2I imageBounds)
    {
        IntakeRegionGuide? guide = recipe.Guides
            .OfType<IntakeRegionGuide>()
            .LastOrDefault(candidate => candidate.Accepted
                && string.Equals(candidate.Role, "application-boundary", StringComparison.OrdinalIgnoreCase));
        return guide is null ? imageBounds : ToNative(guide.Bounds).Intersection(imageBounds);
    }

    private static Rect2I ToNative(Rect2 bounds) => new(
        Mathf.RoundToInt(bounds.Position.X),
        Mathf.RoundToInt(bounds.Position.Y),
        Math.Max(1, Mathf.RoundToInt(bounds.Size.X)),
        Math.Max(1, Mathf.RoundToInt(bounds.Size.Y)));
}
