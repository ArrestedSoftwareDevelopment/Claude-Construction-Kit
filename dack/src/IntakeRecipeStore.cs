using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Dack;

/// <summary>
/// Small RAD persistence adapter for creator-confirmed intake geometry. The
/// level package will ultimately own this recipe; keeping it beside snapshots
/// now makes Workshop corrections repeatable across launches.
/// </summary>
public static class IntakeRecipeStore
{
    public static bool TryLoad(string snapshotId, Vector2I pixelSize, out IntakeRecipe recipe)
    {
        recipe = IntakeRecipe.Empty(snapshotId);
        string path = GetPath(snapshotId);
        if (!File.Exists(path))
            return false;
        try
        {
            IntakeRecipeDocument? document = JsonSerializer.Deserialize<IntakeRecipeDocument>(File.ReadAllText(path));
            if (document is null || !string.Equals(document.snapshotId, snapshotId, StringComparison.Ordinal))
                return false;
            Rect2I imageBounds = new(Vector2I.Zero, pixelSize);
            List<IntakeGuide> guides = [];
            if (document.applicationBoundary is not null)
            {
                Rect2I boundary = new Rect2I(
                    document.applicationBoundary.x,
                    document.applicationBoundary.y,
                    document.applicationBoundary.width,
                    document.applicationBoundary.height).Intersection(imageBounds);
                if (boundary.Size.X >= 8 && boundary.Size.Y >= 8)
                {
                    guides.Add(new IntakeRegionGuide(
                        "application-boundary",
                        "Application Boundary",
                        IntakeGuideAuthority.CreatorConfirmed,
                        true,
                        new Rect2(boundary.Position, boundary.Size),
                        "application-boundary"));
                }
            }
            foreach (IntakeWordDocument word in document.words ?? [])
            {
                Rect2I bounds = new Rect2I(word.x, word.y, word.width, word.height).Intersection(imageBounds);
                if (bounds.Size.X < 2 || bounds.Size.Y < 2)
                    continue;
                guides.Add(new IntakeRegionGuide(
                    $"confirmed-word-{guides.Count + 1:0000}",
                    $"Word {guides.Count + 1}",
                    IntakeGuideAuthority.CreatorConfirmed,
                    true,
                    new Rect2(bounds.Position, bounds.Size),
                    "word")
                {
                    TextLabel = word.label ?? string.Empty,
                    TextLabelAuthority = Enum.TryParse(word.labelAuthority, true, out WordLabelAuthority authority)
                        ? authority
                        : WordLabelAuthority.Unknown
                });
            }
            if (guides.Count == 0)
                return false;
            OcrImportProfile profile = Enum.TryParse(document.ocrProfile, true, out OcrImportProfile parsedProfile)
                ? parsedProfile
                : OcrImportProfile.Balanced;
            recipe = new IntakeRecipe(document.id, snapshotId, Math.Max(2, document.version), guides)
            {
                OcrProfile = profile
            };
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }

    public static bool Save(
        string snapshotId,
        Rect2I applicationBoundary,
        IReadOnlyList<IntakeRegionGuide> words,
        OcrImportProfile ocrProfile = OcrImportProfile.Balanced)
    {
        try
        {
            string path = GetPath(snapshotId);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            IntakeRecipeDocument document = new()
            {
                id = $"intake-{snapshotId}-creator",
                snapshotId = snapshotId,
                version = 4,
                ocrProfile = ocrProfile.ToString(),
                applicationBoundary = new IntakeBoundaryDocument
                {
                    x = applicationBoundary.Position.X,
                    y = applicationBoundary.Position.Y,
                    width = applicationBoundary.Size.X,
                    height = applicationBoundary.Size.Y
                },
                words = words
                    .Where(word => word.Bounds.Size.X >= 2 && word.Bounds.Size.Y >= 2)
                    .Select(word => new IntakeWordDocument
                    {
                        x = Mathf.RoundToInt(word.Bounds.Position.X),
                        y = Mathf.RoundToInt(word.Bounds.Position.Y),
                        width = Mathf.RoundToInt(word.Bounds.Size.X),
                        height = Mathf.RoundToInt(word.Bounds.Size.Y),
                        label = word.TextLabel,
                        labelAuthority = word.TextLabelAuthority.ToString()
                    })
                    .ToList()
            };
            File.WriteAllText(path, JsonSerializer.Serialize(document, new JsonSerializerOptions { WriteIndented = true }));
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    public static string GetPath(string snapshotId)
    {
        string root = ProjectSettings.GlobalizePath("res://");
        return Path.GetFullPath(Path.Combine(root, "snapshots", $"{snapshotId}.dackintake.json"));
    }

    private sealed class IntakeRecipeDocument
    {
        public string id { get; set; } = "";
        public string snapshotId { get; set; } = "";
        public int version { get; set; } = 4;
        public string ocrProfile { get; set; } = OcrImportProfile.Balanced.ToString();
        public IntakeBoundaryDocument? applicationBoundary { get; set; }
        public List<IntakeWordDocument>? words { get; set; } = [];
    }

    private sealed class IntakeBoundaryDocument
    {
        public int x { get; set; }
        public int y { get; set; }
        public int width { get; set; }
        public int height { get; set; }
    }

    private sealed class IntakeWordDocument
    {
        public int x { get; set; }
        public int y { get; set; }
        public int width { get; set; }
        public int height { get; set; }
        public string? label { get; set; }
        public string? labelAuthority { get; set; }
    }
}
