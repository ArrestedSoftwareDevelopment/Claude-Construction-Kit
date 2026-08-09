using Godot;
using System;

namespace Dack;

public enum RegionObjectCollisionMode
{
    VisualOnly,
    OrientedBlock,
    SourceInkMask,
    TextBaseline,
    ClimbSurface
}

public enum RegionObjectAttachmentPolicy
{
    KeepInWorld,
    InheritTransform
}

/// <summary>
/// One movable use of an immutable analyzed paragraph or visual element.
/// SourceBounds always remains in native Snapshot coordinates. Position,
/// scale, rotation, and pivot belong to this placed clone instance.
/// </summary>
public sealed record TransformableRegionObject(
    string Id,
    string SourceRegionId,
    AnalysisRegionKind SourceKind,
    Rect2I SourceBounds,
    Vector2 Position,
    Vector2 Scale,
    float RotationDegrees,
    Vector2 Pivot,
    RegionObjectCollisionMode CollisionMode,
    RegionObjectAttachmentPolicy AttachmentPolicy,
    bool PreserveSourcePixels,
    float Opacity = 1f)
{
    public static TransformableRegionObject FromRegion(AnalysisRegion region)
    {
        if (!IsEligible(region.Kind))
            throw new ArgumentException($"{region.Kind} is not a transformable major region.", nameof(region));

        return new TransformableRegionObject(
            $"region-object-{Guid.NewGuid():N}",
            region.Id,
            region.Kind,
            region.Bounds,
            new Vector2(region.Bounds.Position.X, region.Bounds.Position.Y),
            Vector2.One,
            0f,
            new Vector2(region.Bounds.Size.X, region.Bounds.Size.Y) * 0.5f,
            region.Kind == AnalysisRegionKind.Paragraph
                ? RegionObjectCollisionMode.SourceInkMask
                : RegionObjectCollisionMode.OrientedBlock,
            RegionObjectAttachmentPolicy.InheritTransform,
            true);
    }

    public Transform2D Transform
    {
        get
        {
            Transform2D transform = Transform2D.Identity;
            transform = transform.Translated(Position + Pivot);
            transform = transform.Rotated(Mathf.DegToRad(RotationDegrees));
            transform = transform.Scaled(Scale);
            return transform.Translated(-Pivot);
        }
    }

    public static bool IsEligible(AnalysisRegionKind kind)
        => kind is AnalysisRegionKind.Paragraph
            or AnalysisRegionKind.Line
            or AnalysisRegionKind.VisualElement
            or AnalysisRegionKind.UiObject
            or AnalysisRegionKind.BonusAnchor;
}
