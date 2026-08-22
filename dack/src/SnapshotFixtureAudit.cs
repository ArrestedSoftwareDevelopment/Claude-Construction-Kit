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
    public const string OcrProfileSwitch = "--ocr-profile=";
    private const string FixtureResourcePath = "res://../raw base assets/Test Screenshots and Text files";

    public static bool IsRequested()
        => OS.GetCmdlineUserArgs().Any(argument => argument.StartsWith(CommandLineSwitch, StringComparison.OrdinalIgnoreCase));

    public static void Run()
    {
        string directory = ProjectSettings.GlobalizePath(FixtureResourcePath);
        if (!Directory.Exists(directory))
        {
            GD.PushWarning($"SNAPSHOT FIXTURE AUDIT: directory not found: {directory}");
            return;
        }

        string[] userArguments = OS.GetCmdlineUserArgs();
        string? requestedFixture = userArguments
            .FirstOrDefault(argument => argument.StartsWith(CommandLineSwitch + "=", StringComparison.OrdinalIgnoreCase))?
            [(CommandLineSwitch.Length + 1)..];
        string? profileArgument = userArguments
            .FirstOrDefault(argument => argument.StartsWith(OcrProfileSwitch, StringComparison.OrdinalIgnoreCase))?
            [OcrProfileSwitch.Length..];
        OcrImportProfile profile = Enum.TryParse(profileArgument, true, out OcrImportProfile parsedProfile)
            ? parsedProfile
            : OcrImportProfile.Balanced;
        string[] imagePaths = Directory.GetFiles(directory, "*.png", SearchOption.AllDirectories)
            .Concat(new[] { ProjectSettings.GlobalizePath("res://../Screenshot 2026-07-26 174658.png") })
            .Where(File.Exists)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(path => string.IsNullOrWhiteSpace(requestedFixture)
                || Path.GetFileName(path).Equals(requestedFixture, StringComparison.OrdinalIgnoreCase)
                || path.Contains(requestedFixture, StringComparison.OrdinalIgnoreCase))
            .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        GD.Print($"SNAPSHOT FIXTURE AUDIT: {imagePaths.Length} PNG fixtures from {directory} | OCR {profile}");

        int passed = 0;
        Stopwatch suite = Stopwatch.StartNew();
        foreach (string imagePath in imagePaths)
        {
            try
            {
                SnapshotFixtureResult result = Analyze(imagePath, profile);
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

    private static SnapshotFixtureResult Analyze(string imagePath, OcrImportProfile ocrProfile)
    {
        Stopwatch timer = Stopwatch.StartNew();
        Image image = Image.LoadFromFile(imagePath);
        if (image.IsEmpty())
            throw new InvalidDataException("Godot could not decode the image.");
        image.Convert(Image.Format.Rgba8);

        SnapshotBaseline baseline = SnapshotBaseline.Admit(image, Path.GetFileName(imagePath));
        IntakeRecipe recipe = IntakeRecipe.Empty(baseline.Id) with { OcrProfile = ocrProfile };
        AnalysisRevision analysis = SnapshotAnalyzer.Analyze(baseline, image, recipe);
        string fixtureName = Path.GetFileName(imagePath);
        if (analysis.TextMesh is { Validation.IsValid: false } invalidMesh)
            throw new InvalidDataException(string.Join(" ", invalidMesh.Validation.Errors));
        if (fixtureName.Equals("ANALYSIS SCREENSHOT 10.png", StringComparison.OrdinalIgnoreCase))
            ValidateCreatorConfirmedWordMap(baseline, image, analysis);
        if (fixtureName.Equals("Screenshot 2026-07-26 174658.png", StringComparison.OrdinalIgnoreCase)
            || fixtureName.StartsWith("ANALYSIS SCREENSHOT", StringComparison.OrdinalIgnoreCase)
            || imagePath.Contains("OCR IMPORT TEST", StringComparison.OrdinalIgnoreCase))
        {
            WriteDiagnosticOverlay(image, analysis, Path.GetFileNameWithoutExtension(fixtureName));
            WriteBackgroundField(analysis, Path.GetFileNameWithoutExtension(fixtureName));
        }
        timer.Stop();

        int inkPixels = analysis.InkConfidence.Count(value => value >= 58);
        float inkCoverage = inkPixels / (float)Math.Max(1, image.GetWidth() * image.GetHeight());
        int glyphs = analysis.OfKind(AnalysisRegionKind.Glyph).Count;
        int words = analysis.OfKind(AnalysisRegionKind.Word).Count;
        int probableWordDuplicates = CountProbableWordDuplicates(analysis.OfKind(AnalysisRegionKind.Word));
        int wordOverlaps = CountWordOverlaps(analysis.OfKind(AnalysisRegionKind.Word));
        int blankWords = analysis.OfKind(AnalysisRegionKind.Word).Count(word => word.InkRuns.Length == 0);
        if (analysis.TextMesh is not null && (wordOverlaps != 0 || blankWords != 0))
            throw new InvalidDataException($"Committed OCR mesh violated its invariants: {wordOverlaps} overlaps, {blankWords} blank words.");
        if (Path.GetFileName(imagePath).Equals("ANALYSIS SCREENSHOT 5.png", StringComparison.OrdinalIgnoreCase))
        {
            string wordMap = ProjectSettings.GlobalizePath("res://.godot/snapshot-analysis-5-words.txt");
            File.WriteAllLines(wordMap, analysis.OfKind(AnalysisRegionKind.Word)
                .OrderBy(region => region.Bounds.Position.Y)
                .ThenBy(region => region.Bounds.Position.X)
                .Select(region => $"{region.Bounds.Position.X}\t{region.Bounds.Position.Y}\t{region.Bounds.Size.X}\t{region.Bounds.Size.Y}"));
        }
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
        if (fixtureName.Equals("Screenshot 2026-07-26 174658.png", StringComparison.OrdinalIgnoreCase))
            ValidateWordMutationIsolation(image, baseline, analysis, profile);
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
        if (analysis.TextMesh is null)
            warnings.Add("ocr-mesh-fallback");

        return new SnapshotFixtureResult(
            Path.GetFileName(imagePath),
            image.GetWidth(),
            image.GetHeight(),
            glyphs,
            words,
            probableWordDuplicates,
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

    private static int CountProbableWordDuplicates(IReadOnlyList<AnalysisRegion> words)
    {
        int duplicates = 0;
        for (int i = 0; i < words.Count; i++)
        {
            Rect2I first = words[i].Bounds;
            int firstArea = first.Size.X * first.Size.Y;
            for (int j = i + 1; j < words.Count; j++)
            {
                Rect2I second = words[j].Bounds;
                if (!first.Intersects(second))
                    continue;
                Rect2I overlap = first.Intersection(second);
                int secondArea = second.Size.X * second.Size.Y;
                int overlapArea = overlap.Size.X * overlap.Size.Y;
                float coveredSmaller = overlapArea / (float)Math.Max(1, Math.Min(firstArea, secondArea));
                float widthRatio = Math.Min(first.Size.X, second.Size.X) / (float)Math.Max(first.Size.X, second.Size.X);
                if (coveredSmaller >= 0.72f && widthRatio >= 0.55f)
                    duplicates++;
            }
        }
        return duplicates;
    }

    private static int CountWordOverlaps(IReadOnlyList<AnalysisRegion> words)
    {
        int overlaps = 0;
        for (int i = 0; i < words.Count; i++)
        {
            for (int j = i + 1; j < words.Count; j++)
            {
                Rect2I overlap = words[i].Bounds.Intersection(words[j].Bounds);
                if (overlap.Size.X > 0 && overlap.Size.Y > 0)
                    overlaps++;
            }
        }
        return overlaps;
    }

    private static void ValidateWordMutationIsolation(
        Image original,
        SnapshotBaseline baseline,
        AnalysisRevision analysis,
        PlayfieldProfile profile)
    {
        AnalysisRegion? target = analysis.OfKind(AnalysisRegionKind.Word)
            .FirstOrDefault(word => word.InkRuns.Length >= 2 && word.Bounds.Size.X >= 5);
        if (target is null)
            throw new InvalidDataException("Mutation isolation check could not find a supported word.");
        Image clone = Image.CreateFromData(
            original.GetWidth(), original.GetHeight(), false, original.GetFormat(), original.GetData());
        clone.Convert(Image.Format.Rgba8);
        CapturedPageFrame frame = new(
            ImageTexture.CreateFromImage(clone),
            clone,
            original,
            baseline.PixelSize,
            baseline.SourceName,
            baseline,
            analysis,
            new RegionRuntimeState(),
            [], [], [], [], [],
            profile);
        byte[] before = clone.GetData();
        CloneMutationResult result = WorkingCloneMutationService.Erase(frame, target);
        if (result.PixelsChanged <= 0 || frame.RegionState.IsActive(target.Id))
            throw new InvalidDataException("Authoritative word mutation did not erase/deactivate its target.");

        byte[] after = clone.GetData();
        Rect2I allowed = target.Bounds.Grow(1).Intersection(new Rect2I(Vector2I.Zero, baseline.PixelSize));
        int width = baseline.PixelSize.X;
        for (int y = 0; y < baseline.PixelSize.Y; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (allowed.HasPoint(new Vector2I(x, y)))
                    continue;
                int pixel = (y * width + x) * 4;
                for (int channel = 0; channel < 4; channel++)
                    if (before[pixel + channel] != after[pixel + channel])
                        throw new InvalidDataException("Word mutation changed pixels outside the authoritative word face.");
            }
        }
    }

    private static void ValidateCreatorConfirmedWordMap(SnapshotBaseline baseline, Image image, AnalysisRevision automatic)
    {
        AnalysisRegion[] proposals = automatic.OfKind(AnalysisRegionKind.Word).Take(3).ToArray();
        if (proposals.Length != 3)
            throw new InvalidDataException("Snapshot Workshop smoke check needs at least three automatic word proposals.");

        IntakeGuide[] guides = proposals.Select((proposal, index) => (IntakeGuide)new IntakeRegionGuide(
            $"fixture-confirmed-word-{index + 1}",
            $"Fixture word {index + 1}",
            IntakeGuideAuthority.CreatorConfirmed,
            true,
            new Rect2(proposal.Bounds.Position, proposal.Bounds.Size),
            "word")).ToArray();
        IntakeRecipe recipe = new($"fixture-{baseline.Id}", baseline.Id, 2, guides);
        AnalysisRevision confirmed = SnapshotAnalyzer.Analyze(baseline, image, recipe);
        if (confirmed.OfKind(AnalysisRegionKind.Word).Count != guides.Length)
            throw new InvalidDataException("Creator-confirmed word guides did not replace the automatic word layer exactly.");
        if (confirmed.AppliedGuideIds.Length != guides.Length)
            throw new InvalidDataException("Creator-confirmed word guide identity was not retained in the Analysis revision.");
        if (string.Equals(automatic.Id, confirmed.Id, StringComparison.Ordinal))
            throw new InvalidDataException("Creator-confirmed geometry did not produce a distinct Analysis revision identity.");
    }

    private static Rect2[] Bounds(AnalysisRevision analysis, AnalysisRegionKind kind)
        => analysis.OfKind(kind).Select(region => new Rect2(region.Bounds.Position, region.Bounds.Size)).ToArray();

    private static void WriteDiagnosticOverlay(Image source, AnalysisRevision analysis, string fixtureName)
    {
        Image overlay = Image.CreateFromData(source.GetWidth(), source.GetHeight(), false, source.GetFormat(), source.GetData());
        overlay.Convert(Image.Format.Rgba8);
        bool wordFocused = fixtureName.StartsWith("ANALYSIS SCREENSHOT", StringComparison.OrdinalIgnoreCase);
        if (!wordFocused)
        {
            foreach (AnalysisRegion line in analysis.OfKind(AnalysisRegionKind.Line))
                Stroke(overlay, line.Bounds, new Color("#00E5FF"));
            foreach (AnalysisRegion glyph in analysis.OfKind(AnalysisRegionKind.Glyph))
                Stroke(overlay, glyph.Bounds, new Color("#FF2BD6"));
        }
        foreach (AnalysisRegion word in analysis.OfKind(AnalysisRegionKind.Word))
            Stroke(overlay, word.Bounds, new Color("#46E06F"));
        foreach (AnalysisRegion uiObject in analysis.OfKind(AnalysisRegionKind.UiObject))
            Stroke(overlay, uiObject.Bounds, new Color("#FFD23F"));
        string safeName = string.Concat(fixtureName.Select(character => char.IsLetterOrDigit(character) ? character : '-'));
        string output = ProjectSettings.GlobalizePath($"res://.godot/snapshot-{safeName}-regions.png");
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

    private static void WriteBackgroundField(AnalysisRevision analysis, string fixtureName)
    {
        Image field = Image.CreateEmpty(
            analysis.Background.ImageWidth,
            analysis.Background.ImageHeight,
            false,
            Image.Format.Rgba8);
        for (int y = 0; y < field.GetHeight(); y++)
        {
            for (int x = 0; x < field.GetWidth(); x++)
                field.SetPixel(x, y, analysis.Background.At(x, y));
        }
        string safeName = string.Concat(fixtureName.Select(character => char.IsLetterOrDigit(character) ? character : '-'));
        field.SavePng(ProjectSettings.GlobalizePath($"res://.godot/snapshot-{safeName}-background.png"));
    }

    private sealed record SnapshotFixtureResult(
        string Name,
        int Width,
        int Height,
        int Glyphs,
        int Words,
        int ProbableWordDuplicates,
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
            return $"SNAPSHOT FIXTURE | {Name} | {Width}x{Height} | glyph {Glyphs} word {Words} worddup {ProbableWordDuplicates} line {Lines} para {Paragraphs} visual {VisualElements} anchor {Anchors} | top {TopPlayset}: fit {NaturalFit:P0} cost {ConstructionCost:P0} conf {Confidence:P0} | ink {InkCoverage:P1} | {Milliseconds:0}ms | {warning}";
        }
    }
}
