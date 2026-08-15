using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace Dack;

public sealed class DackLevelManifest
{
    public string format { get; set; } = "dacklevel";
    public int version { get; set; } = 1;
    public string name { get; set; } = "";
    public string sourceMode { get; set; } = "";
    public string sourceSnapshotPath { get; set; } = "";
    public string sourceSnapshotName { get; set; } = "";
    public bool editorMode { get; set; } = true;
    public string playsetMode { get; set; } = "";
    public string platformerMode { get; set; } = "";
    public bool safetyFloor { get; set; }
    public bool textTerrainEnabled { get; set; }
    public bool textDestructionEnabled { get; set; }
    public bool gunEnabled { get; set; }
    public bool enemyAiEnabled { get; set; } = true;
    public bool enemyTracksPlayer { get; set; } = true;
    public bool enemyProjectilesEnabled { get; set; } = true;
    public bool partialDamageEnabled { get; set; } = true;
    public float enemyShotRangeUnits { get; set; } = 34f;
    public int playerMaxHealth { get; set; } = 3;
    public int playerHealth { get; set; } = 3;
    public int enemyShotDamage { get; set; } = 1;
    public int playerShotPower { get; set; } = 1;
    public bool explosionsDamageText { get; set; } = true;
    public bool onomatopoeiaEnabled { get; set; } = true;
    public int platformerScore { get; set; }
    public int platformerLives { get; set; } = 3;
    public int platformerDeaths { get; set; }
    public float hudX { get; set; } = 18f;
    public float hudY { get; set; } = 78f;
    public float actorSizeMultiplier { get; set; }
    public float textUnitPixels { get; set; }
    public List<LevelWorldObject> worldObjects { get; set; } = [];
    public List<LevelActor> actors { get; set; } = [];
    public List<LevelEnemySpawnBinding> enemySpawnBindings { get; set; } = [];
}

public sealed class LevelEnemySpawnBinding
{
    public string markerId { get; set; } = "";
    public string enemyTemplateId { get; set; } = "";

    public static LevelEnemySpawnBinding FromBinding(EnemySpawnBinding binding)
        => new() { markerId = binding.MarkerId, enemyTemplateId = binding.EnemyTemplateId };

    public EnemySpawnBinding ToBinding() => new(markerId, enemyTemplateId);
}

public sealed class LevelWorldObject
{
    public string instanceId { get; set; } = "";
    public string kind { get; set; } = "";
    public string markerRole { get; set; } = "";
    public float startX { get; set; }
    public float startY { get; set; }
    public float endX { get; set; }
    public float endY { get; set; }
    public float thicknessUnits { get; set; }
    public float speedUnits { get; set; }
    public float phase { get; set; }
    public float rangeUnits { get; set; }
    public bool visibleInPlay { get; set; }
    public bool useCustomTint { get; set; }
    public string tint { get; set; } = "";
    public float opacity { get; set; }

    public static LevelWorldObject FromWorldObject(WorldObject worldObject)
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

    public WorldObject ToWorldObject()
    {
        WorldObjectKind parsedKind = Enum.TryParse(kind, out WorldObjectKind worldObjectKind)
            ? worldObjectKind
            : WorldObjectKind.Platform;
        MarkerRole parsedRole = Enum.TryParse(markerRole, out MarkerRole role)
            ? role
            : MarkerRole.None;
        Color parsedTint = string.IsNullOrWhiteSpace(tint) ? default : new Color("#" + tint);
        WorldObject restored = new(
            parsedKind,
            new Vector2(startX, startY),
            new Vector2(endX, endY),
            thicknessUnits,
            speedUnits,
            phase,
            rangeUnits,
            parsedRole,
            visibleInPlay,
            useCustomTint,
            parsedTint,
            opacity);
        return string.IsNullOrWhiteSpace(instanceId) ? restored : restored with { InstanceId = instanceId };
    }
}

public sealed class LevelActor
{
    public int index { get; set; }
    public string entityId { get; set; } = "";
    public string name { get; set; } = "";
    public string animationSourceId { get; set; } = "";
    public string animationSource { get; set; } = "";
    public string motionState { get; set; } = "";
    public bool visible { get; set; }
    public bool playable { get; set; }
    public bool facingRight { get; set; }
    public bool manualPlacement { get; set; }
    public int shotToughness { get; set; } = 1;
    public float radarRangeUnits { get; set; } = 28f;
    public string aiMode { get; set; } = "Default";
    public bool textAware { get; set; } = true;
    public bool? canFireProjectiles { get; set; }
    public string projectileCardId { get; set; } = "";
    public string effectCardId { get; set; } = "";
    public string tint { get; set; } = "ffffff";
    public float opacity { get; set; } = 1f;
    public bool shadowEnabled { get; set; } = true;
    public string ambientTarget { get; set; } = "Observe";
    public float laserOffsetDistance { get; set; } = 140f;
    public float laserOffsetAngleDegrees { get; set; } = -25f;
    public bool bashText { get; set; }
    public bool wanderWhenIdle { get; set; } = true;
    public bool napWhenIdle { get; set; } = true;
    public float x { get; set; }
    public float y { get; set; }
    public float width { get; set; }
    public float height { get; set; }

    public static LevelActor FromActor(ActorView actor, int index, string animationSource)
        => new()
        {
            index = index,
            entityId = actor.EntityId,
            name = actor.ActorName,
            animationSourceId = animationSource,
            animationSource = animationSource,
            motionState = actor.MotionState.ToString(),
            visible = actor.Visible,
            playable = actor.IsPlayable,
            facingRight = actor.FacingRight,
            manualPlacement = actor.ManualPlacement,
            shotToughness = actor.ShotToughness,
            radarRangeUnits = actor.RadarRangeUnits,
            aiMode = actor.AiMode.ToString(),
            textAware = actor.TextAware,
            canFireProjectiles = actor.CanFireProjectiles,
            projectileCardId = actor.ProjectileCardId,
            effectCardId = actor.EffectCardId,
            tint = actor.ActorTint.ToHtml(false),
            opacity = actor.ActorOpacity,
            shadowEnabled = actor.ShadowEnabled,
            ambientTarget = actor.AmbientTarget.ToString(),
            laserOffsetDistance = actor.LaserOffsetDistance,
            laserOffsetAngleDegrees = actor.LaserOffsetAngleDegrees,
            bashText = actor.BashText,
            wanderWhenIdle = actor.WanderWhenIdle,
            napWhenIdle = actor.NapWhenIdle,
            x = actor.Position.X,
            y = actor.Position.Y,
            width = actor.Size.X,
            height = actor.Size.Y
        };
}

public static class DackLevelCodec
{
    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    public static string Serialize(DackLevelManifest manifest)
    {
        Validate(manifest);
        return JsonSerializer.Serialize(manifest, WriteOptions);
    }

    public static bool TryDeserialize(string json, out DackLevelManifest? manifest, out string error)
    {
        try
        {
            manifest = JsonSerializer.Deserialize<DackLevelManifest>(json);
            if (manifest is null)
                throw new InvalidDataException("Level data was empty.");
            manifest.worldObjects ??= [];
            manifest.actors ??= [];
            manifest.enemySpawnBindings ??= [];
            Validate(manifest);
            error = "";
            return true;
        }
        catch (Exception exception)
        {
            manifest = null;
            error = exception.Message;
            return false;
        }
    }

    public static void SaveAtomic(string path, DackLevelManifest manifest)
    {
        string? directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(directory))
            Directory.CreateDirectory(directory);
        string temporaryPath = path + ".tmp-" + Guid.NewGuid().ToString("N");
        try
        {
            File.WriteAllText(temporaryPath, Serialize(manifest));
            File.Move(temporaryPath, path, true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    public static bool TryLoad(string path, out DackLevelManifest? manifest, out string error)
    {
        if (!File.Exists(path))
        {
            manifest = null;
            error = "Level file does not exist.";
            return false;
        }
        try
        {
            return TryDeserialize(File.ReadAllText(path), out manifest, out error);
        }
        catch (Exception exception)
        {
            manifest = null;
            error = exception.Message;
            return false;
        }
    }

    private static void Validate(DackLevelManifest manifest)
    {
        if (!string.Equals(manifest.format, "dacklevel", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"Unsupported level format '{manifest.format}'.");
        if (manifest.version < 1 || manifest.version > 1)
            throw new InvalidDataException($"Unsupported dacklevel version {manifest.version}.");
    }
}
