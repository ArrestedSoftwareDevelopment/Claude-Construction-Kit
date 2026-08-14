using Godot;
using System;
using System.Collections.Generic;
using System.IO;

namespace Dack;

public sealed record CapturedPageFrame(
    Texture2D Texture,
    Image Image,
    Image OriginalImage,
    Vector2I PixelSize,
    string SourceName,
    SnapshotBaseline Baseline,
    AnalysisRevision Analysis,
    RegionRuntimeState RegionState,
    Rect2[] TextPlatforms,
    Rect2[] TextBricks,
    Rect2[] TextWords,
    Rect2[] TextLines,
    Rect2[] BonusAnchors,
    PlayfieldProfile Profile
);

public static class CapturedPageImportModule
{
    private const int MinTextRowInkPixels = 8;
    private const int MinTextRowSpan = 8;
    private const int MinTextBandInkPixels = 8;
    private const int MinTextBandWidth = 4;
    private const float LocalContrastThreshold = 0.105f;
    private const float LightInkContrastThreshold = 0.075f;

    private static readonly string[] CandidatePaths =
    [
        "res://../Screenshot 2026-07-26 174658.png",
        "res://assets/captured/current-page.png"
    ];

    public static CapturedPageFrame? TryLoadDefault()
    {
        foreach (string resourcePath in CandidatePaths)
        {
            CapturedPageFrame? loaded = TryLoadResource(resourcePath);
            if (loaded is not null)
                return loaded;
        }

        return null;
    }

    public static CapturedPageFrame? TryLoadResource(string resourcePath)
    {
        string filePath = ProjectSettings.GlobalizePath(resourcePath);
        if (!File.Exists(filePath))
            return null;

        Image source = Image.LoadFromFile(filePath);
        if (source.IsEmpty())
            return null;

        return CreateFromImage(source, Path.GetFileName(filePath));
    }

    public static CapturedPageFrame? CreateFromImage(Image source, string sourceName)
    {
        if (source is null || source.IsEmpty() || source.GetWidth() <= 0 || source.GetHeight() <= 0)
            return null;

        Image original = Image.CreateFromData(
            source.GetWidth(),
            source.GetHeight(),
            false,
            source.GetFormat(),
            source.GetData()
        );
        original.Convert(Image.Format.Rgba8);

        Image clone = CopyImage(original);
        SnapshotBaseline baseline = SnapshotBaseline.Admit(original, sourceName);
        IntakeRecipe recipe = IntakeRecipeStore.TryLoad(baseline.Id, baseline.PixelSize, out IntakeRecipe storedRecipe)
            ? storedRecipe
            : IntakeRecipe.Empty(baseline.Id);
        AnalysisRevision analysis = SnapshotAnalyzer.Analyze(baseline, original, recipe);
        Rect2[] platforms = Rectangles(analysis, AnalysisRegionKind.Platform);
        Rect2[] bricks = Rectangles(analysis, AnalysisRegionKind.Glyph);
        Rect2[] words = Rectangles(analysis, AnalysisRegionKind.Word);
        Rect2[] lines = Rectangles(analysis, AnalysisRegionKind.Line);
        Rect2[] bonusAnchors = Rectangles(analysis, AnalysisRegionKind.BonusAnchor);
        PlayfieldProfile profile = PlayfieldProfiler.Analyze(
            original,
            platforms,
            bricks,
            words,
            lines,
            bonusAnchors,
            analysis.OfKind(AnalysisRegionKind.Paragraph).Count,
            analysis.OfKind(AnalysisRegionKind.VisualElement).Count);

        return new CapturedPageFrame(
            ImageTexture.CreateFromImage(clone),
            clone,
            original,
            new Vector2I(clone.GetWidth(), clone.GetHeight()),
            sourceName,
            baseline,
            analysis,
            new RegionRuntimeState(),
            platforms,
            bricks,
            words,
            lines,
            bonusAnchors,
            profile
        );
    }

    public static CapturedPageFrame Reanalyze(CapturedPageFrame current, IntakeRecipe recipe)
    {
        Image original = CopyImage(current.OriginalImage);
        Image clone = CopyImage(original);
        AnalysisRevision analysis = SnapshotAnalyzer.Analyze(current.Baseline, original, recipe);
        Rect2[] platforms = Rectangles(analysis, AnalysisRegionKind.Platform);
        Rect2[] bricks = Rectangles(analysis, AnalysisRegionKind.Glyph);
        Rect2[] words = Rectangles(analysis, AnalysisRegionKind.Word);
        Rect2[] lines = Rectangles(analysis, AnalysisRegionKind.Line);
        Rect2[] bonusAnchors = Rectangles(analysis, AnalysisRegionKind.BonusAnchor);
        PlayfieldProfile profile = PlayfieldProfiler.Analyze(
            original,
            platforms,
            bricks,
            words,
            lines,
            bonusAnchors,
            analysis.OfKind(AnalysisRegionKind.Paragraph).Count,
            analysis.OfKind(AnalysisRegionKind.VisualElement).Count);

        return new CapturedPageFrame(
            ImageTexture.CreateFromImage(clone),
            clone,
            original,
            current.PixelSize,
            current.SourceName,
            current.Baseline,
            analysis,
            new RegionRuntimeState(),
            platforms,
            bricks,
            words,
            lines,
            bonusAnchors,
            profile);
    }

    private static Image CopyImage(Image source)
    {
        Image copy = Image.CreateFromData(
            source.GetWidth(),
            source.GetHeight(),
            false,
            source.GetFormat(),
            source.GetData());
        copy.Convert(Image.Format.Rgba8);
        return copy;
    }

    private static Rect2[] Rectangles(AnalysisRevision analysis, AnalysisRegionKind kind)
    {
        IReadOnlyList<AnalysisRegion> regions = analysis.OfKind(kind);
        Rect2[] rectangles = new Rect2[regions.Count];
        for (int i = 0; i < regions.Count; i++)
            rectangles[i] = new Rect2(regions[i].Bounds.Position, regions[i].Bounds.Size);
        return rectangles;
    }

    private static Rect2[] DetectTextPlatforms(Image image)
    {
        List<Rect2> platforms = [];
        bool inBand = false;
        int bandStartY = 0;
        int bandMinX = image.GetWidth();
        int bandMaxX = 0;
        int bandDarkPixels = 0;

        for (int y = 0; y < image.GetHeight(); y++)
        {
            int rowMinX = image.GetWidth();
            int rowMaxX = 0;
            int rowDarkPixels = 0;

            for (int x = 0; x < image.GetWidth(); x++)
            {
                if (!IsTextInkPixel(image, x, y))
                    continue;

                rowDarkPixels++;
                rowMinX = Math.Min(rowMinX, x);
                rowMaxX = Math.Max(rowMaxX, x);
            }

            bool textRow = rowDarkPixels >= MinTextRowInkPixels && rowMaxX - rowMinX >= MinTextRowSpan;
            if (textRow)
            {
                if (!inBand)
                {
                    inBand = true;
                    bandStartY = y;
                    bandMinX = rowMinX;
                    bandMaxX = rowMaxX;
                    bandDarkPixels = 0;
                }

                bandMinX = Math.Min(bandMinX, rowMinX);
                bandMaxX = Math.Max(bandMaxX, rowMaxX);
                bandDarkPixels += rowDarkPixels;
            }
            else if (inBand)
            {
                AddTextBand(platforms, bandStartY, y - 1, bandMinX, bandMaxX, bandDarkPixels);
                inBand = false;
            }
        }

        if (inBand)
            AddTextBand(platforms, bandStartY, image.GetHeight() - 1, bandMinX, bandMaxX, bandDarkPixels);

        return platforms.ToArray();
    }

    private static Rect2[] DetectTextBricks(Image image)
    {
        List<Rect2> bricks = [];
        bool inBand = false;
        int bandStartY = 0;
        int bandMinX = image.GetWidth();
        int bandMaxX = 0;
        int bandDarkPixels = 0;

        for (int y = 0; y < image.GetHeight(); y++)
        {
            int rowMinX = image.GetWidth();
            int rowMaxX = 0;
            int rowDarkPixels = 0;

            for (int x = 0; x < image.GetWidth(); x++)
            {
                if (!IsTextInkPixel(image, x, y))
                    continue;

                rowDarkPixels++;
                rowMinX = Math.Min(rowMinX, x);
                rowMaxX = Math.Max(rowMaxX, x);
            }

            bool textRow = rowDarkPixels >= MinTextRowInkPixels && rowMaxX - rowMinX >= MinTextRowSpan;
            if (textRow)
            {
                if (!inBand)
                {
                    inBand = true;
                    bandStartY = y;
                    bandMinX = rowMinX;
                    bandMaxX = rowMaxX;
                    bandDarkPixels = 0;
                }

                bandMinX = Math.Min(bandMinX, rowMinX);
                bandMaxX = Math.Max(bandMaxX, rowMaxX);
                bandDarkPixels += rowDarkPixels;
            }
            else if (inBand)
            {
                AddTextBricks(bricks, image, bandStartY, y - 1, bandMinX, bandMaxX, bandDarkPixels);
                inBand = false;
            }
        }

        if (inBand)
            AddTextBricks(bricks, image, bandStartY, image.GetHeight() - 1, bandMinX, bandMaxX, bandDarkPixels);

        return bricks.ToArray();
    }

    private static Rect2[] DetectTextWords(Image image)
    {
        List<Rect2> words = [];
        bool inBand = false;
        int bandStartY = 0;
        int bandMinX = image.GetWidth();
        int bandMaxX = 0;
        int bandDarkPixels = 0;

        for (int y = 0; y < image.GetHeight(); y++)
        {
            int rowMinX = image.GetWidth();
            int rowMaxX = 0;
            int rowDarkPixels = 0;

            for (int x = 0; x < image.GetWidth(); x++)
            {
                if (!IsTextInkPixel(image, x, y))
                    continue;

                rowDarkPixels++;
                rowMinX = Math.Min(rowMinX, x);
                rowMaxX = Math.Max(rowMaxX, x);
            }

            bool textRow = rowDarkPixels >= MinTextRowInkPixels && rowMaxX - rowMinX >= MinTextRowSpan;
            if (textRow)
            {
                if (!inBand)
                {
                    inBand = true;
                    bandStartY = y;
                    bandMinX = rowMinX;
                    bandMaxX = rowMaxX;
                    bandDarkPixels = 0;
                }

                bandMinX = Math.Min(bandMinX, rowMinX);
                bandMaxX = Math.Max(bandMaxX, rowMaxX);
                bandDarkPixels += rowDarkPixels;
            }
            else if (inBand)
            {
                AddTextRuns(words, image, bandStartY, y - 1, bandMinX, bandMaxX, bandDarkPixels, 3, 220);
                inBand = false;
            }
        }

        if (inBand)
            AddTextRuns(words, image, bandStartY, image.GetHeight() - 1, bandMinX, bandMaxX, bandDarkPixels, 3, 220);

        return words.ToArray();
    }

    private static Rect2[] DetectTextLines(Image image)
    {
        List<Rect2> lines = [];
        bool inBand = false;
        int bandStartY = 0;
        int bandMinX = image.GetWidth();
        int bandMaxX = 0;
        int bandDarkPixels = 0;

        for (int y = 0; y < image.GetHeight(); y++)
        {
            int rowMinX = image.GetWidth();
            int rowMaxX = 0;
            int rowDarkPixels = 0;

            for (int x = 0; x < image.GetWidth(); x++)
            {
                if (!IsTextInkPixel(image, x, y))
                    continue;

                rowDarkPixels++;
                rowMinX = Math.Min(rowMinX, x);
                rowMaxX = Math.Max(rowMaxX, x);
            }

            bool textRow = rowDarkPixels >= 18 && rowMaxX - rowMinX >= 24;
            if (textRow)
            {
                if (!inBand)
                {
                    inBand = true;
                    bandStartY = y;
                    bandMinX = rowMinX;
                    bandMaxX = rowMaxX;
                    bandDarkPixels = 0;
                }

                bandMinX = Math.Min(bandMinX, rowMinX);
                bandMaxX = Math.Max(bandMaxX, rowMaxX);
                bandDarkPixels += rowDarkPixels;
            }
            else if (inBand)
            {
                AddTextLine(lines, bandStartY, y - 1, bandMinX, bandMaxX, bandDarkPixels);
                inBand = false;
            }
        }

        if (inBand)
            AddTextLine(lines, bandStartY, image.GetHeight() - 1, bandMinX, bandMaxX, bandDarkPixels);

        return lines.ToArray();
    }

    private static void AddTextBand(List<Rect2> platforms, int startY, int endY, int minX, int maxX, int darkPixels)
    {
        int height = endY - startY + 1;
        int width = maxX - minX + 1;

        if (height is < 2 or > 36 || width < MinTextBandWidth || darkPixels < MinTextBandInkPixels)
            return;

        platforms.Add(new Rect2(minX, startY + height - 1, width, 3));
    }

    private static void AddTextBricks(List<Rect2> bricks, Image image, int startY, int endY, int minX, int maxX, int darkPixels)
    {
        AddTextRuns(bricks, image, startY, endY, minX, maxX, darkPixels, 1, 42);
    }

    private static void AddTextRuns(List<Rect2> runs, Image image, int startY, int endY, int minX, int maxX, int darkPixels, int gapColumns, int maxRunWidth)
    {
        int height = endY - startY + 1;
        int width = maxX - minX + 1;

        if (height is < 2 or > 36 || width < MinTextBandWidth || darkPixels < MinTextBandInkPixels)
            return;

        int runStartX = -1;
        int lastDarkX = -1;
        int emptyColumns = 0;

        for (int x = minX; x <= maxX; x++)
        {
            bool darkColumn = false;
            for (int y = startY; y <= endY; y++)
            {
                if (!IsTextInkPixel(image, x, y))
                    continue;

                darkColumn = true;
                break;
            }

            if (darkColumn)
            {
                if (runStartX < 0)
                    runStartX = x;

                lastDarkX = x;
                emptyColumns = 0;
            }
            else if (runStartX >= 0)
            {
                emptyColumns++;
                if (emptyColumns > gapColumns)
                {
                    AddTextRun(runs, image, runStartX, lastDarkX, startY, endY, maxRunWidth);
                    runStartX = -1;
                    lastDarkX = -1;
                    emptyColumns = 0;
                }
            }
        }

        if (runStartX >= 0)
            AddTextRun(runs, image, runStartX, lastDarkX, startY, endY, maxRunWidth);
    }

    private static void AddTextRun(List<Rect2> runs, Image image, int startX, int endX, int startY, int endY, int maxRunWidth)
    {
        int width = endX - startX + 1;
        if (width < 2 || width > maxRunWidth)
            return;

        int exactMinX = endX;
        int exactMaxX = startX;
        int exactMinY = endY;
        int exactMaxY = startY;
        int darkPixels = 0;

        for (int y = startY; y <= endY; y++)
        {
            for (int x = startX; x <= endX; x++)
            {
                if (!IsTextInkPixel(image, x, y))
                    continue;

                exactMinX = Math.Min(exactMinX, x);
                exactMaxX = Math.Max(exactMaxX, x);
                exactMinY = Math.Min(exactMinY, y);
                exactMaxY = Math.Max(exactMaxY, y);
                darkPixels++;
            }
        }

        if (darkPixels == 0)
            return;

        runs.Add(new Rect2(
            exactMinX,
            exactMinY,
            Math.Max(1, exactMaxX - exactMinX + 1),
            Math.Max(1, exactMaxY - exactMinY + 1)
        ));
    }

    private static void AddTextLine(List<Rect2> lines, int startY, int endY, int minX, int maxX, int darkPixels)
    {
        int height = endY - startY + 1;
        int width = maxX - minX + 1;

        if (height is < 2 or > 36 || width < MinTextBandWidth || darkPixels < MinTextBandInkPixels)
            return;

        lines.Add(new Rect2(minX - 1, startY - 1, width + 2, Math.Max(6, height + 2)));
    }

    private static Rect2[] DetectBonusAnchors(Image image)
    {
        List<Rect2> anchors = [];
        bool[,] visited = new bool[image.GetWidth(), image.GetHeight()];

        for (int y = 0; y < image.GetHeight(); y += 2)
        {
            for (int x = 0; x < image.GetWidth(); x += 2)
            {
                if (visited[x, y] || !IsBonusAnchorPixel(image.GetPixel(x, y)))
                    continue;

                Rect2I component = FloodComponent(image, visited, new Vector2I(x, y), IsBonusAnchorPixel);
                if (component.Size.X is < 8 or > 220 || component.Size.Y is < 8 or > 80)
                    continue;

                float ratio = component.Size.X / (float)Math.Max(1, component.Size.Y);
                if (ratio < 0.7f || ratio > 8f)
                    continue;

                anchors.Add(new Rect2(component.Position, component.Size));
            }
        }

        return anchors.ToArray();
    }

    private static Rect2I FloodComponent(Image image, bool[,] visited, Vector2I start, Func<Color, bool> predicate)
    {
        Queue<Vector2I> pending = [];
        pending.Enqueue(start);
        visited[start.X, start.Y] = true;
        int minX = start.X;
        int minY = start.Y;
        int maxX = start.X;
        int maxY = start.Y;

        while (pending.Count > 0)
        {
            Vector2I point = pending.Dequeue();
            minX = Math.Min(minX, point.X);
            minY = Math.Min(minY, point.Y);
            maxX = Math.Max(maxX, point.X);
            maxY = Math.Max(maxY, point.Y);

            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (Math.Abs(dx) + Math.Abs(dy) != 1)
                        continue;

                    Vector2I next = point + new Vector2I(dx, dy);
                    if (next.X < 0 || next.Y < 0 || next.X >= image.GetWidth() || next.Y >= image.GetHeight())
                        continue;

                    if (visited[next.X, next.Y] || !predicate(image.GetPixel(next.X, next.Y)))
                        continue;

                    visited[next.X, next.Y] = true;
                    pending.Enqueue(next);
                }
            }
        }

        return new Rect2I(minX, minY, maxX - minX + 1, maxY - minY + 1);
    }

    private static bool IsTextInkPixel(Image image, int x, int y)
    {
        return IsDarkTextPixel(image.GetPixel(x, y)) || HasLocalContrast(image, x, y);
    }

    private static bool IsDarkTextPixel(Color pixel)
    {
        if (pixel.A < 0.5f)
            return false;

        float luminance = pixel.R * 0.2126f + pixel.G * 0.7152f + pixel.B * 0.0722f;
        float chroma = Math.Max(pixel.R, Math.Max(pixel.G, pixel.B)) - Math.Min(pixel.R, Math.Min(pixel.G, pixel.B));
        return luminance < 0.55f && (luminance < 0.42f || chroma < 0.18f);
    }

    private static bool HasLocalContrast(Image image, int x, int y)
    {
        Color pixel = image.GetPixel(x, y);
        if (pixel.A < 0.5f)
            return false;

        float pixelLuminance = Luminance(pixel);
        float backgroundLuminance = 0;
        int samples = 0;

        for (int dy = -4; dy <= 4; dy += 4)
        {
            for (int dx = -4; dx <= 4; dx += 4)
            {
                if (dx == 0 && dy == 0)
                    continue;

                int sx = Math.Clamp(x + dx, 0, image.GetWidth() - 1);
                int sy = Math.Clamp(y + dy, 0, image.GetHeight() - 1);
                backgroundLuminance += Luminance(image.GetPixel(sx, sy));
                samples++;
            }
        }

        if (samples == 0)
            return false;

        float background = backgroundLuminance / samples;
        float contrast = background - pixelLuminance;
        if (contrast > LocalContrastThreshold)
            return true;

        float chroma = Math.Max(pixel.R, Math.Max(pixel.G, pixel.B)) - Math.Min(pixel.R, Math.Min(pixel.G, pixel.B));
        return contrast > LightInkContrastThreshold && pixelLuminance < 0.74f && chroma < 0.22f;
    }

    private static bool IsBonusAnchorPixel(Color pixel)
    {
        if (pixel.A < 0.5f)
            return false;

        float luminance = Luminance(pixel);
        float chroma = Math.Max(pixel.R, Math.Max(pixel.G, pixel.B)) - Math.Min(pixel.R, Math.Min(pixel.G, pixel.B));
        return chroma > 0.18f && luminance > 0.18f && luminance < 0.92f;
    }

    private static float Luminance(Color pixel)
    {
        return pixel.R * 0.2126f + pixel.G * 0.7152f + pixel.B * 0.0722f;
    }
}
