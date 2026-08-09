using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;

namespace Dack;

public enum AnalysisRegionKind
{
    Glyph,
    Word,
    Line,
    Paragraph,
    Platform,
    BonusAnchor,
    UiObject,
    VisualElement
}

public readonly record struct PixelRun(int Y, int StartX, int Length);

public sealed record SnapshotBaseline(
    string Id,
    string ContentHash,
    Vector2I PixelSize,
    string PixelFormat,
    string SourceName
)
{
    public static SnapshotBaseline Admit(Image nativeImage, string sourceName)
    {
        byte[] pixels = nativeImage.GetData();
        string hash = Convert.ToHexString(SHA256.HashData(pixels)).ToLowerInvariant();
        return new SnapshotBaseline(
            $"snapshot-{hash[..16]}",
            hash,
            new Vector2I(nativeImage.GetWidth(), nativeImage.GetHeight()),
            "rgba8-srgb",
            sourceName);
    }
}

public sealed record AnalysisRegion(
    string Id,
    AnalysisRegionKind Kind,
    Rect2I Bounds,
    PixelRun[] InkRuns,
    string[] MemberIds,
    float Confidence
)
{
    public string Label { get; init; } = string.Empty;
    public WordLabelAuthority LabelAuthority { get; init; } = WordLabelAuthority.Unknown;
    public string LineId { get; init; } = string.Empty;
    public int ReadingOrder { get; init; } = -1;
}

/// <summary>
/// A coarse, native-coordinate background field. It deliberately stores no
/// resized pixels: OCR previews and editor zoom are derived views only.
/// </summary>
public sealed class BackgroundField
{
    private readonly Color[] _tiles;

    public BackgroundField(int imageWidth, int imageHeight, int tileSize, Color[] tiles)
    {
        ImageWidth = imageWidth;
        ImageHeight = imageHeight;
        TileSize = tileSize;
        Columns = Math.Max(1, (imageWidth + tileSize - 1) / tileSize);
        Rows = Math.Max(1, (imageHeight + tileSize - 1) / tileSize);
        _tiles = tiles;
    }

    public int ImageWidth { get; }
    public int ImageHeight { get; }
    public int TileSize { get; }
    public int Columns { get; }
    public int Rows { get; }

    public Color At(int x, int y)
    {
        int column = Math.Clamp(x / TileSize, 0, Columns - 1);
        int row = Math.Clamp(y / TileSize, 0, Rows - 1);
        return _tiles[row * Columns + column];
    }
}

public sealed class AnalysisRevision
{
    private readonly Dictionary<AnalysisRegionKind, AnalysisRegion[]> _byKind;
    private readonly Dictionary<string, AnalysisRegion> _byId;
    private readonly Dictionary<long, List<AnalysisRegion>> _spatial = [];
    private const int SpatialCellSize = 96;

    public AnalysisRevision(
        string id,
        string snapshotId,
        string algorithmVersion,
        BackgroundField background,
        byte[] inkConfidence,
        IReadOnlyList<AnalysisRegion> regions,
        IReadOnlyList<string> appliedGuideIds,
        TextMeshRevision? textMesh = null,
        string textAnalysisStatus = "")
    {
        Id = id;
        SnapshotId = snapshotId;
        AlgorithmVersion = algorithmVersion;
        Background = background;
        InkConfidence = inkConfidence;
        Regions = regions
            .GroupBy(region => region.Id, StringComparer.Ordinal)
            .Select(group =>
            {
                AnalysisRegion first = group.First();
                string[] members = group.SelectMany(region => region.MemberIds).Distinct(StringComparer.Ordinal).ToArray();
                return first with { MemberIds = members };
            })
            .ToArray();
        AppliedGuideIds = appliedGuideIds.ToArray();
        TextMesh = textMesh;
        TextAnalysisStatus = textAnalysisStatus;
        _byKind = Regions.GroupBy(region => region.Kind)
            .ToDictionary(group => group.Key, group => group.ToArray());
        _byId = Regions.ToDictionary(region => region.Id, region => region);
        BuildSpatialIndex();
    }

    public string Id { get; }
    public string SnapshotId { get; }
    public string AlgorithmVersion { get; }
    public BackgroundField Background { get; }
    public byte[] InkConfidence { get; }
    public AnalysisRegion[] Regions { get; }
    public string[] AppliedGuideIds { get; }
    public TextMeshRevision? TextMesh { get; }
    public string TextAnalysisStatus { get; }

    public IReadOnlyList<AnalysisRegion> OfKind(AnalysisRegionKind kind)
        => _byKind.TryGetValue(kind, out AnalysisRegion[]? regions) ? regions : Array.Empty<AnalysisRegion>();

    public bool TryGetRegion(string regionId, out AnalysisRegion region)
        => _byId.TryGetValue(regionId, out region!);

    public IEnumerable<AnalysisRegion> Query(Rect2I bounds, AnalysisRegionKind? kind = null)
    {
        HashSet<string> yielded = [];
        int minCellX = Math.Max(0, bounds.Position.X / SpatialCellSize);
        int minCellY = Math.Max(0, bounds.Position.Y / SpatialCellSize);
        int maxCellX = Math.Max(minCellX, Math.Max(0, bounds.End.X - 1) / SpatialCellSize);
        int maxCellY = Math.Max(minCellY, Math.Max(0, bounds.End.Y - 1) / SpatialCellSize);

        for (int cellY = minCellY; cellY <= maxCellY; cellY++)
        {
            for (int cellX = minCellX; cellX <= maxCellX; cellX++)
            {
                if (!_spatial.TryGetValue(SpatialKey(cellX, cellY), out List<AnalysisRegion>? candidates))
                    continue;

                foreach (AnalysisRegion candidate in candidates)
                {
                    if ((kind is null || candidate.Kind == kind)
                        && candidate.Bounds.Intersects(bounds)
                        && yielded.Add(candidate.Id))
                        yield return candidate;
                }
            }
        }
    }

    public byte InkAt(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Background.ImageWidth || y >= Background.ImageHeight)
            return 0;
        return InkConfidence[y * Background.ImageWidth + x];
    }

    private void BuildSpatialIndex()
    {
        foreach (AnalysisRegion region in Regions)
        {
            int minCellX = Math.Max(0, region.Bounds.Position.X / SpatialCellSize);
            int minCellY = Math.Max(0, region.Bounds.Position.Y / SpatialCellSize);
            int maxCellX = Math.Max(minCellX, Math.Max(0, region.Bounds.End.X - 1) / SpatialCellSize);
            int maxCellY = Math.Max(minCellY, Math.Max(0, region.Bounds.End.Y - 1) / SpatialCellSize);
            for (int y = minCellY; y <= maxCellY; y++)
            {
                for (int x = minCellX; x <= maxCellX; x++)
                {
                    long key = SpatialKey(x, y);
                    if (!_spatial.TryGetValue(key, out List<AnalysisRegion>? bucket))
                        _spatial[key] = bucket = [];
                    bucket.Add(region);
                }
            }
        }
    }

    private static long SpatialKey(int x, int y) => ((long)y << 32) | (uint)x;
}

public sealed class RegionRuntimeState
{
    private readonly HashSet<string> _inactive = [];

    public bool IsActive(string regionId) => !_inactive.Contains(regionId);
    public void Deactivate(string regionId) => _inactive.Add(regionId);
    public void Reset() => _inactive.Clear();
}
