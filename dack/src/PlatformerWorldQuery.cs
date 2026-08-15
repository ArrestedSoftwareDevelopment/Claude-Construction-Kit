using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Dack;

public readonly record struct PlatformerActorCollider(
    string Id,
    string Name,
    Rect2 Bounds);

public readonly record struct PlatformerActorContact(
    string ActorId,
    string ActorName,
    Rect2 Overlap);

public readonly record struct PlatformerSpawnRule(
    string MarkerId,
    Vector2 Position,
    int IntervalSeconds,
    int BurstCount,
    int MaxActive)
{
    public static PlatformerSpawnRule FromWorldObject(WorldObject marker)
        => new(
            marker.InstanceId,
            marker.Center,
            Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(marker.SpeedUnits)), 1, 10),
            Mathf.Clamp(Mathf.RoundToInt(marker.ThicknessUnits), 1, 10),
            Mathf.Clamp(Mathf.RoundToInt(marker.RangeUnits), 1, 10));
}

public readonly record struct PlatformerVerticalMotion(
    Vector2 Position,
    Vector2 Velocity,
    bool Grounded);

/// <summary>
/// Immutable per-frame view of Platformer geometry and actor collision bounds.
/// Game rules consume this value without reaching into Godot scene objects.
/// </summary>
public sealed class PlatformerWorldQuery
{
    private readonly Rect2[] _solidSurfaces;
    private readonly WorldObject[] _lineSurfaces;
    private readonly PlatformerActorCollider[] _hostiles;
    private readonly PlatformerSpawnRule[] _spawnRules;

    public Rect2 PlayBounds { get; }
    public float TextUnitPixels { get; }
    public float ElapsedSeconds { get; }
    public float LandingSupportRatio { get; }
    public Rect2? GoalBounds { get; }
    public Vector2? StartMarkerCenter { get; }
    public IReadOnlyList<Rect2> SolidSurfaces => _solidSurfaces;
    public IReadOnlyList<WorldObject> LineSurfaces => _lineSurfaces;
    public IReadOnlyList<PlatformerActorCollider> Hostiles => _hostiles;
    public IReadOnlyList<PlatformerSpawnRule> SpawnRules => _spawnRules;

    public PlatformerWorldQuery(
        Rect2 playBounds,
        float textUnitPixels,
        float elapsedSeconds,
        float landingSupportRatio,
        IEnumerable<Rect2> solidSurfaces,
        IEnumerable<WorldObject> lineSurfaces,
        IEnumerable<PlatformerActorCollider> hostiles,
        Rect2? goalBounds,
        Vector2? startMarkerCenter,
        IEnumerable<PlatformerSpawnRule> spawnRules)
    {
        PlayBounds = playBounds;
        TextUnitPixels = Math.Max(1f, textUnitPixels);
        ElapsedSeconds = elapsedSeconds;
        LandingSupportRatio = Mathf.Clamp(landingSupportRatio, 0.05f, 1f);
        _solidSurfaces = solidSurfaces?.ToArray() ?? [];
        _lineSurfaces = lineSurfaces?.ToArray() ?? [];
        _hostiles = hostiles?.ToArray() ?? [];
        GoalBounds = goalBounds;
        StartMarkerCenter = startMarkerCenter;
        _spawnRules = spawnRules?.ToArray() ?? [];
    }

    public PlatformerVerticalMotion ResolveVertical(
        Vector2 previousPosition,
        Vector2 proposedPosition,
        Vector2 velocity,
        Vector2 actorSize,
        bool clampToTop)
    {
        bool grounded = false;
        Rect2 nextBounds = new(proposedPosition, actorSize);
        float previousBottom = previousPosition.Y + actorSize.Y;

        foreach (WorldObject surface in _lineSurfaces)
        {
            float centerX = proposedPosition.X + actorSize.X * 0.5f;
            float surfaceY = surface.SurfaceYAt(centerX, TextUnitPixels, ElapsedSeconds);
            if (velocity.Y >= 0
                && previousBottom <= surfaceY + TextUnitPixels * 0.4f
                && nextBounds.End.Y >= surfaceY
                && surface.ContainsXRange(nextBounds.Position.X, nextBounds.End.X, TextUnitPixels, ElapsedSeconds)
                && HasEnoughLandingSupport(nextBounds, surface.Bounds(TextUnitPixels, ElapsedSeconds)))
            {
                proposedPosition.Y = surfaceY - actorSize.Y;
                velocity.Y = 0;
                grounded = true;
                nextBounds = new Rect2(proposedPosition, actorSize);
            }
        }

        if (!grounded)
        {
            foreach (Rect2 surface in _solidSurfaces)
            {
                if (velocity.Y >= 0
                    && previousBottom <= surface.Position.Y + 2f
                    && nextBounds.End.Y >= surface.Position.Y
                    && nextBounds.Position.X < surface.End.X
                    && nextBounds.End.X > surface.Position.X
                    && HasEnoughLandingSupport(nextBounds, surface))
                {
                    proposedPosition.Y = surface.Position.Y - actorSize.Y;
                    velocity.Y = 0;
                    grounded = true;
                    nextBounds = new Rect2(proposedPosition, actorSize);
                }
            }
        }

        if (clampToTop && proposedPosition.Y < PlayBounds.Position.Y)
        {
            proposedPosition.Y = PlayBounds.Position.Y;
            velocity.Y = 0;
        }

        return new PlatformerVerticalMotion(proposedPosition, velocity, grounded);
    }

    public PlatformerActorContact? FindHostileContact(Rect2 actorBounds, float minimumOverlapRatio = 0.12f)
    {
        foreach (PlatformerActorCollider hostile in _hostiles)
        {
            if (!HasSignificantOverlap(actorBounds, hostile.Bounds, minimumOverlapRatio, out Rect2 overlap))
                continue;
            return new PlatformerActorContact(hostile.Id, hostile.Name, overlap);
        }

        return null;
    }

    public bool ReachedGoal(Rect2 actorBounds)
        => GoalBounds is Rect2 goal && actorBounds.Intersects(goal, true);

    public bool HasGroundSupportAhead(Rect2 actorBounds, float direction)
    {
        float motionUnit = Math.Max(TextUnitPixels, 10f);
        float probeWidth = Mathf.Clamp(actorBounds.Size.X * 0.32f, 4f, motionUnit * 0.9f);
        float lookAhead = Mathf.Clamp(motionUnit * 0.35f, 3f, actorBounds.Size.X * 0.45f);
        float probeDepth = Math.Max(5f, motionUnit * 0.65f);
        float probeX = direction >= 0
            ? actorBounds.End.X + lookAhead - probeWidth
            : actorBounds.Position.X - lookAhead;
        Rect2 footProbe = new(new Vector2(probeX, actorBounds.End.Y - 2f), new Vector2(probeWidth, probeDepth));

        foreach (WorldObject surface in _lineSurfaces)
        {
            float centerX = footProbe.GetCenter().X;
            if (!surface.ContainsXRange(footProbe.Position.X, footProbe.End.X, TextUnitPixels, ElapsedSeconds))
                continue;
            float surfaceY = surface.SurfaceYAt(centerX, TextUnitPixels, ElapsedSeconds);
            if (surfaceY >= actorBounds.End.Y - 3f && surfaceY <= footProbe.End.Y)
                return true;
        }

        return _solidSurfaces.Any(surface => SurfaceSupportsFootProbe(footProbe, actorBounds.End.Y, surface));
    }

    public static Rect2 InsetActorBounds(Vector2 position, Vector2 size, float insetRatio = 0.18f)
        => new Rect2(position, size).Grow(-Mathf.Min(size.X, size.Y) * Mathf.Clamp(insetRatio, 0f, 0.45f));

    public static bool HasSignificantOverlap(
        Rect2 first,
        Rect2 second,
        float minimumOverlapRatio,
        out Rect2 overlap)
    {
        overlap = first.Intersection(second);
        float overlapArea = Math.Max(0, overlap.Size.X) * Math.Max(0, overlap.Size.Y);
        float firstArea = Math.Max(0, first.Size.X) * Math.Max(0, first.Size.Y);
        float secondArea = Math.Max(0, second.Size.X) * Math.Max(0, second.Size.Y);
        float smallerArea = Math.Min(firstArea, secondArea);
        return smallerArea > 0 && overlapArea > smallerArea * Mathf.Clamp(minimumOverlapRatio, 0f, 1f);
    }

    private bool HasEnoughLandingSupport(Rect2 actorBounds, Rect2 surface)
    {
        float overlap = Math.Min(actorBounds.End.X, surface.End.X) - Math.Max(actorBounds.Position.X, surface.Position.X);
        return overlap > 0 && overlap >= LandingSupportRatio * actorBounds.Size.X;
    }

    private static bool SurfaceSupportsFootProbe(Rect2 footProbe, float actorBottom, Rect2 surface)
    {
        if (surface.Position.Y < actorBottom - 3f || surface.Position.Y > footProbe.End.Y)
            return false;
        float overlap = Math.Min(footProbe.End.X, surface.End.X) - Math.Max(footProbe.Position.X, surface.Position.X);
        return overlap > 0;
    }
}
