using Godot;
using System.Collections.Generic;
using System.Linq;

namespace Dack;

/// <summary>
/// Persistence projection for immutable authored world objects. Serialization
/// DTOs remain data-only and neither Main nor LevelDocument reimplements the
/// coordinate, enum, appearance, or stable-identity conversion.
/// </summary>
public static class WorldObjectLevelAdapter
{
    public static LevelWorldObject Capture(WorldObject worldObject)
        => new()
        {
            instanceId = worldObject.InstanceId,
            kind = worldObject.Kind.ToString(),
            markerRole = worldObject.MarkerRole.ToString(),
            startX = worldObject.Start.X,
            startY = worldObject.Start.Y,
            endX = worldObject.End.X,
            endY = worldObject.End.Y,
            thicknessUnits = worldObject.ThicknessUnits,
            speedUnits = worldObject.SpeedUnits,
            phase = worldObject.Phase,
            rangeUnits = worldObject.RangeUnits,
            visibleInPlay = worldObject.VisibleInPlay,
            useCustomTint = worldObject.UseCustomTint,
            tint = worldObject.Tint.ToHtml(false),
            opacity = worldObject.Opacity
        };

    public static WorldObject Resolve(LevelWorldObject stored)
    {
        WorldObjectKind kind = System.Enum.TryParse(stored.kind, out WorldObjectKind parsedKind)
            ? parsedKind
            : WorldObjectKind.Platform;
        MarkerRole role = System.Enum.TryParse(stored.markerRole, out MarkerRole parsedRole)
            ? parsedRole
            : MarkerRole.None;
        Color tint = string.IsNullOrWhiteSpace(stored.tint) ? default : new Color("#" + stored.tint);
        WorldObject restored = new(
            kind,
            new Vector2(stored.startX, stored.startY),
            new Vector2(stored.endX, stored.endY),
            stored.thicknessUnits,
            stored.speedUnits,
            stored.phase,
            stored.rangeUnits,
            role,
            stored.visibleInPlay,
            stored.useCustomTint,
            tint,
            stored.opacity);
        return string.IsNullOrWhiteSpace(stored.instanceId)
            ? restored
            : restored with { InstanceId = stored.instanceId };
    }

    public static List<LevelWorldObject> CaptureAll(IEnumerable<WorldObject> worldObjects)
        => worldObjects.Select(Capture).ToList();

    public static WorldObject[] ResolveAll(IEnumerable<LevelWorldObject> worldObjects)
        => worldObjects.Select(Resolve).ToArray();
}
