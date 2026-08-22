using Godot;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Dack;

public enum WordLabelAuthority
{
    Unknown,
    Fallback,
    Ocr,
    CreatorCorrected
}

public sealed record OcrLayoutWord(
    string ProposalId,
    string LineId,
    int ReadingOrder,
    Rect2I Bounds,
    string Text,
    float Confidence);

public sealed record OcrLayoutRevision(
    string Provider,
    string ProviderVersion,
    string Language,
    Rect2I ApplicationBoundary,
    IReadOnlyList<OcrLayoutWord> Words);

public enum OcrPreprocessMode
{
    NativeColor,
    HighContrastGrayscale
}

public readonly record struct OcrLayoutRequest(
    int PageSegmentationMode,
    OcrPreprocessMode PreprocessMode,
    string PassId)
{
    public static OcrLayoutRequest Primary => new(3, OcrPreprocessMode.NativeColor, "primary");
    public static OcrLayoutRequest Recovery(string passId) => new(11, OcrPreprocessMode.HighContrastGrayscale, passId);
}

public sealed record TextMeshWord(
    string Id,
    string LineId,
    int ReadingOrder,
    Rect2I CellBounds,
    Rect2I InkBounds,
    PixelRun[] InkRuns,
    string Label,
    WordLabelAuthority LabelAuthority,
    float OcrConfidence,
    float InkOccupancy);

public sealed record TextMeshValidation(
    bool IsValid,
    int OverlapCount,
    int BlankObjectCount,
    string[] Errors);

public sealed record TextMeshRevision(
    string AlgorithmVersion,
    Rect2I ApplicationBoundary,
    IReadOnlyList<TextMeshWord> Words,
    TextMeshValidation Validation,
    string OcrProvider);

public interface IOcrLayoutProvider
{
    bool TryRead(
        Image nativeImage,
        Rect2I applicationBoundary,
        OcrLayoutRequest request,
        out OcrLayoutRevision? layout,
        out string status);
}

/// <summary>
/// Development provider for the structured page-layout seam. Shipping can
/// replace this process boundary with LibTesseract without changing the mesh.
/// </summary>
public sealed class TesseractLayoutProvider : IOcrLayoutProvider
{
    private static readonly string[] Candidates =
    [
        @"C:\Program Files\Tesseract-OCR\tesseract.exe",
        @"C:\Program Files (x86)\Tesseract-OCR\tesseract.exe",
        "tesseract"
    ];

    public bool TryRead(
        Image nativeImage,
        Rect2I applicationBoundary,
        OcrLayoutRequest request,
        out OcrLayoutRevision? layout,
        out string status)
    {
        layout = null;
        string? executable = ResolveExecutable();
        if (executable is null)
        {
            status = "Tesseract is unavailable.";
            return false;
        }

        string inputPath = Path.Combine(Path.GetTempPath(), $"dack-layout-{Guid.NewGuid():N}.png");
        try
        {
            Image sample = nativeImage.GetRegion(applicationBoundary);
            if (request.PreprocessMode == OcrPreprocessMode.HighContrastGrayscale)
                ApplyHighContrastGrayscale(sample);
            if (sample.SavePng(inputPath) != Error.Ok)
            {
                status = "Could not create the OCR analysis view.";
                return false;
            }

            ProcessStartInfo start = new(executable)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            start.ArgumentList.Add(inputPath);
            start.ArgumentList.Add("stdout");
            start.ArgumentList.Add("--psm");
            start.ArgumentList.Add(request.PageSegmentationMode.ToString(CultureInfo.InvariantCulture));
            start.ArgumentList.Add("-l");
            start.ArgumentList.Add("eng");
            start.ArgumentList.Add("tsv");

            using Process process = Process.Start(start)!;
            string output = process.StandardOutput.ReadToEnd();
            string error = process.StandardError.ReadToEnd();
            if (!process.WaitForExit(15000))
            {
                try { process.Kill(true); } catch { }
                status = "Page-layout OCR exceeded 15 seconds.";
                return false;
            }
            if (process.ExitCode != 0)
            {
                status = string.IsNullOrWhiteSpace(error) ? "Page-layout OCR failed." : error.Trim();
                return false;
            }

            List<OcrLayoutWord> words = ParseTsv(output, applicationBoundary.Position, request.PassId);
            layout = new OcrLayoutRevision(
                request.PreprocessMode == OcrPreprocessMode.NativeColor
                    ? "tesseract-cli"
                    : "tesseract-cli-high-contrast",
                "5.x",
                "eng",
                applicationBoundary,
                words);
            status = $"Tesseract proposed {words.Count} words.";
            return words.Count > 0;
        }
        catch (Win32Exception exception)
        {
            status = exception.Message;
            return false;
        }
        catch (InvalidOperationException exception)
        {
            status = exception.Message;
            return false;
        }
        finally
        {
            try
            {
                if (File.Exists(inputPath))
                    File.Delete(inputPath);
            }
            catch
            {
                // Best-effort temporary-file cleanup.
            }
        }
    }

    private static List<OcrLayoutWord> ParseTsv(string tsv, Vector2I offset, string passId)
    {
        List<OcrLayoutWord> words = [];
        int order = 0;
        foreach (string row in tsv.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries).Skip(1))
        {
            string[] fields = row.Split('\t');
            if (fields.Length < 12 || fields[0] != "5")
                continue;
            if (!int.TryParse(fields[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out int left)
                || !int.TryParse(fields[7], NumberStyles.Integer, CultureInfo.InvariantCulture, out int top)
                || !int.TryParse(fields[8], NumberStyles.Integer, CultureInfo.InvariantCulture, out int width)
                || !int.TryParse(fields[9], NumberStyles.Integer, CultureInfo.InvariantCulture, out int height)
                || !float.TryParse(fields[10], NumberStyles.Float, CultureInfo.InvariantCulture, out float confidence)
                || width < 2 || height < 2)
                continue;

            string text = string.Join(" ", fields.Skip(11)).Trim();
            if (text.Length == 0)
                continue;
            string lineId = $"ocr-line-{passId}-{fields[1]}-{fields[2]}-{fields[3]}-{fields[4]}";
            string proposalId = $"ocr-word-{passId}-{fields[1]}-{fields[2]}-{fields[3]}-{fields[4]}-{fields[5]}";
            words.Add(new OcrLayoutWord(
                proposalId,
                lineId,
                order++,
                new Rect2I(left + offset.X, top + offset.Y, width, height),
                text,
                Math.Clamp(confidence / 100f, 0f, 1f)));
        }
        return words;
    }

    private static void ApplyHighContrastGrayscale(Image image)
    {
        image.Convert(Image.Format.Rgba8);
        int width = image.GetWidth();
        int height = image.GetHeight();
        if (width <= 0 || height <= 0)
            return;

        double sum = 0;
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            Color pixel = image.GetPixel(x, y);
            sum += pixel.R * 0.2126 + pixel.G * 0.7152 + pixel.B * 0.0722;
        }

        float midpoint = (float)(sum / (width * (double)height));
        const float contrast = 1.65f;
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            Color pixel = image.GetPixel(x, y);
            float luminance = pixel.R * 0.2126f + pixel.G * 0.7152f + pixel.B * 0.0722f;
            float adjusted = Mathf.Clamp((luminance - midpoint) * contrast + midpoint, 0f, 1f);
            image.SetPixel(x, y, new Color(adjusted, adjusted, adjusted, 1f));
        }
    }

    private static string? ResolveExecutable()
    {
        foreach (string candidate in Candidates)
        {
            if (!candidate.Contains('\\') || File.Exists(candidate))
                return candidate;
        }
        return null;
    }
}
