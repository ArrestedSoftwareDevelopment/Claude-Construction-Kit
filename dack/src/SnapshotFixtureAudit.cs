using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace Dack;

/// <summary>
/// Developer-only regression audit for the raw fixture vault. Invoke Godot with
/// `-- --audit-snapshot-fixtures`; ordinary application startup does no work.
/// The audit is intentionally read-only and never copies fixture content into
/// the distributable project.
/// </summary>
public static class SnapshotFixtureAudit
{
    public const string CommandLineSwitch = "--audit-snapshot-fixtures";
    private const string FixtureResourcePath = "res://../raw base assets/Test Screenshots and Text files";

    public static bool IsRequested()
        => OS.GetCmdlineUserArgs().Any(argument => string.Equals(argument, CommandLineSwitch, StringComparison.OrdinalIgnoreCase));

    public static void Run()
    {
        string directory = ProjectSettings.GlobalizePath(FixtureResourcePath);
        if (!Directory.Exists(directory))
        {
            GD.PushWarning($"SNAPSHOT FIXTURE AUDIT: directory not found: {directory}");
            return;
        }

        string[] imagePaths = Directory.GetFiles(directory, "*.png", SearchOption.TopDirectoryOnly)
            .Concat(new[] { ProjectSettings.GlobalizePath("res://../Screenshot 2026-07-26 174658.png") })
            .Where(File.Exists)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        GD.Print($"SNAPSHOT FIXTURE AUDIT: {imagePaths.Length} PNG fixtures from {directory}");

        int passed = 0;
        Stopwatch suite = Stopwatch.StartNew();
        foreach (string imagePath in imagePaths)
        {
            try
            {
                SnapshotFixtureResult result = Analyze(imagePath);
                passed++;
                GD.Print(result.ToLogLine());
            }
            catch (Exception exception)
            {
                GD.PushError($"SNAPSHOT FIXTURE FAIL | {Path.GetFileName(imagePath)} | {exception.GetType().Name}: {exception.Message}");
            }
        }

        suite.Stop();
        GD.Print($"SNAPSHOT FIXTURE AUDIT COMPLETE: {passed}/{imagePaths.Length} analyzed in {suite.Elapsed.TotalSeconds:0.00}s");
    }

    private static SnapshotFixtureResult Analyze(string imagePath)
    {
        Stopwatch timer = Stopwatch.StartNew();
        Image image = Image.LoadFromFile(imagePath);
        if (image.IsEmpty())
            throw new InvalidDataException("Godot could not decode the image.");
        image.Convert(Image.Format.Rgba8);

        SnapshotBaseline baseline = SnapshotBaseline.Admit(image, Path.GetFileName(imagePath));
        AnalysisRevision analysis = SnapshotAnalyzer.Analyze(baseline, image, IntakeRecipe.Empty(baseline.Id));
        if (Path.GetFileName(imagePath).Equals("Screenshot 2026-07-26 174658.png", StringComparison.OrdinalIgnoreCase))
            WriteDiagnosticOverlay(image, analysis);
        timer.Stop();

        int inkPixels = analysis.InkConfidence.Count(value => value >= 58);
        float inkCoverage = inkPixels / (float)Math.Max(1, image.GetWidth() * image.GetHeight());
        int glyphs = analysis.OfKind(AnalysisRegionKind.Glyph).Count;
        int words = analysis.OfKind(AnalysisRegionKind.Word).Count;
        int lines = analysis.OfKind(AnalysisRegionKind.Line).Count;
        int anchors = analysis.OfKind(AnalysisRegionKind.BonusAnchor).Count;
        int paragraphs = analysis.OfKind(AnalysisRegionKind.Paragraph).Count;
        int visualElements = analysis.OfKind(AnalysisRegionKind.VisualElement).Count;
        Rect2[] platforms = Bounds(analysis, AnalysisRegionKind.Platform);
        Rect2[] glyphBounds = Bounds(analysis, AnalysisRegionKind.Glyph);
        Rect2[] wordBounds = Bounds(analysis, AnalysisRegionKind.Word);
        Rect2[] lineBounds = Bounds(analysis, AnalysisRegionKind.Line);
        Rect2[] anchorBounds = Bounds(analysis, AnalysisRegionKind.BonusAnchor);
        PlayfieldProfile profile = PlayfieldProfiler.Analyze(
            image,
            platforms,
            glyphBounds,
            wordBounds,
            lineBounds,
            anchorBounds,
            paragraphs,
            visualElements);
        PlayfieldRecommendation? top = profile.Recommendations.FirstOrDefault();
        List<string> warnings = [];
        bool sparseDesktopFixture = string.Equals(Path.GetFileName(imagePath), "Desktop.png", StringComparison.OrdinalIgnoreCase);
        if (inkCoverage > 0.45f)
            warnings.Add("foreground-heavy");
        if (glyphs == 0 && inkCoverage > 0.002f && !sparseDesktopFixture)
            warnings.Add("ink-without-glyphs");
        if (sparseDesktopFixture && anchors < 5)
            warnings.Add("missing-desktop-objects");
        if (lines > 240)
            warnings.Add("possible-grid-pollution");
        if (anchors > 180)
            warnings.Add("possible-object-fragmentation");

        return new SnapshotFixtureResult(
            Path.GetFileName(imagePath),
            image.GetWidth(),
            image.GetHeight(),
            glyphs,
            words,
            lines,
            anchors,
            paragraphs,
            visualElements,
            inkCoverage,
            timer.Elapsed.TotalMilliseconds,
            top?.Playset ?? "none",
            top?.NaturalFit ?? 0f,
            top?.ConstructionCost ?? 1f,
            top?.Confidence ?? 0f,
            warnings.ToArray());
    }

    private static Rect2[] Bounds(AnalysisRevision analysis, AnalysisRegionKind kind)
        => analysis.OfKind(kind).Select(region => new Rect2(region.Bounds.Position, region.Bounds.Size)).ToArray();

    private static void WriteDiagnosticOverlay(Image source, AnalysisRevision analysis)
    {
        Image overlay = Image.CreateFromData(source.GetWidth(), source.GetHeight(), false, source.GetFormat(), source.GetData());
        overlay.Convert(Image.Format.Rgba8);
        foreach (AnalysisRegion line in analysis.OfKind(AnalysisRegionKind.Line))
            Stroke(overlay, line.Bounds, new Color("#00E5FF"));
        foreach (AnalysisRegion word in analysis.OfKind(AnalysisRegionKind.Word))
            Stroke(overlay, word.Bounds, new Color("#46E06F"));
        foreach (AnalysisRegion glyph in analysis.OfKind(AnalysisRegionKind.Glyph))
            Stroke(overlay, glyph.Bounds, new Color("#FF2BD6"));
        foreach (AnalysisRegion uiObject in analysis.OfKind(AnalysisRegionKind.UiObject))
            Stroke(overlay, uiObject.Bounds, new Color("#FFD23F"));
        string output = ProjectSettings.GlobalizePath("res://.godot/snapshot-default-regions.png");
        overlay.SavePng(output);
    }

    private static void Stroke(Image image, Rect2I bounds, Color color)
    {
        Rect2I clipped = bounds.Intersection(new Rect2I(0, 0, image.GetWidth(), image.GetHeight()));
        if (clipped.Size.X <= 0 || clipped.Size.Y <= 0)
            return;
        int left = clipped.Position.X;
        int top = clipped.Position.Y;
        int right = clipped.End.X - 1;
        int bottom = clipped.End.Y - 1;
        for (int x = left; x <= right; x++)
        {
            image.SetPixel(x, top, color);
            image.SetPixel(x, bottom, color);
        }
        for (int y = top; y <= bottom; y++)
        {
            image.SetPixel(left, y, color);
            image.SetPixel(right, y, color);
        }
    }

    private sealed record SnapshotFixtureResult(
        string Name,
        int Width,
        int Height,
        int Glyphs,
        int Words,
        int Lines,
        int Anchors,
        int Paragraphs,
        int VisualElements,
        float InkCoverage,
        double Milliseconds,
        string TopPlayset,
        float NaturalFit,
        float ConstructionCost,
        float Confidence,
        string[] Warnings)
    {
        public string ToLogLine()
        {
            string warning = Warnings.Length == 0 ? "ok" : string.Join(',', Warnings);
            return $"SNAPSHOT FIXTURE | {Name} | {Width}x{Height} | glyph {Glyphs} word {Words} line {Lines} para {Paragraphs} visual {VisualElements} anchor {Anchors} | top {TopPlayset}: fit {NaturalFit:P0} cost {ConstructionCost:P0} conf {Confidence:P0} | ink {InkCoverage:P1} | {Milliseconds:0}ms | {warning}";
        }
    }
}
