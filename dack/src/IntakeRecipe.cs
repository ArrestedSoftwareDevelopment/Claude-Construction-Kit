using Godot;
using System;
using System.Collections.Generic;

namespace Dack;

public enum IntakeGridTopology
{
    Rectangular,
    HexPointy,
    HexFlat
}

public enum IntakeGuideAuthority
{
    Suggestion,
    Preferred,
    CreatorConfirmed
}

public enum OcrImportProfile
{
    Fast,
    Balanced,
    Thorough
}

/// <summary>
/// Human-authored intake evidence. Guides are overlays in snapshot-pixel
/// coordinates; they never resize, repaint, or otherwise own source pixels.
/// </summary>
public abstract record IntakeGuide(
    string Id,
    string Label,
    IntakeGuideAuthority Authority,
    bool Accepted
);

public sealed record IntakeGridGuide(
    string Id,
    string Label,
    IntakeGuideAuthority Authority,
    bool Accepted,
    IntakeGridTopology Topology,
    Vector2 Origin,
    Vector2 CellSize,
    Vector2I CellCount,
    float RotationDegrees,
    Rect2 Bounds
) : IntakeGuide(Id, Label, Authority, Accepted);

public sealed record IntakeRegionGuide(
    string Id,
    string Label,
    IntakeGuideAuthority Authority,
    bool Accepted,
    Rect2 Bounds,
    string Role
) : IntakeGuide(Id, Label, Authority, Accepted)
{
    public string TextLabel { get; init; } = string.Empty;
    public WordLabelAuthority TextLabelAuthority { get; init; } = WordLabelAuthority.Unknown;
}

public sealed record IntakeRecipe(
    string Id,
    string SnapshotId,
    int Version,
    IReadOnlyList<IntakeGuide> Guides
)
{
    public OcrImportProfile OcrProfile { get; init; } = OcrImportProfile.Balanced;

    public static IntakeRecipe Empty(string snapshotId)
        => new($"intake-{snapshotId}", snapshotId, 1, Array.Empty<IntakeGuide>());
}

public interface IIntakeAnalysisGuideContributor
{
    void Contribute(IntakeGuide guide, AnalysisGuideHints hints);
}

/// <summary>
/// Extension point for the later draggable rectangular/hex workbench. The
/// analyzer may consume these hints, but ordinary capture and analysis remain
/// complete when this object is empty.
/// </summary>
public sealed class AnalysisGuideHints
{
    public List<Rect2I> PreferForeground { get; } = [];
    public List<Rect2I> PreferBackground { get; } = [];
    public List<Rect2I> ForceObjectRegions { get; } = [];
}
