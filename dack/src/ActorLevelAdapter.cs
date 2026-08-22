using Godot;
using System;

namespace Dack;

/// <summary>
/// Scene adapter between source-linked level actor data and ActorView. The
/// authoritative document remains Godot-free; this is the single temporary
/// projection boundary used by load, Undo/Redo, and the live editor.
/// </summary>
public static class ActorLevelAdapter
{
    public static LevelActor Capture(ActorView actor, int index, string sourceId)
        => LevelActor.FromActor(actor, index, sourceId);

    public static void Apply(
        ActorView actor,
        LevelActorInstance instance,
        EditableSpriteModel fallbackModel,
        SpriteAnimationSet? animationOverride = null,
        EditableSpriteModel? modelOverride = null,
        bool? nativeFacesRightOverride = null,
        Vector2? homePositionOverride = null,
        bool? playableOverride = null)
        => Apply(
            actor,
            instance.ToResolved(),
            fallbackModel,
            animationOverride,
            modelOverride,
            nativeFacesRightOverride,
            homePositionOverride,
            playableOverride);

    public static void Apply(
        ActorView actor,
        LevelActor saved,
        EditableSpriteModel fallbackModel,
        SpriteAnimationSet? animationOverride = null,
        EditableSpriteModel? modelOverride = null,
        bool? nativeFacesRightOverride = null,
        Vector2? homePositionOverride = null,
        bool? playableOverride = null)
    {
        string sourceId = string.IsNullOrWhiteSpace(saved.animationSourceId)
            ? saved.animationSource
            : saved.animationSourceId;
        LevelActor defaults = LevelActorCardDefaults.Resolve(sourceId, saved.playable);

        if (!string.IsNullOrWhiteSpace(saved.entityId))
            actor.EntityId = saved.entityId;
        actor.ActorName = string.IsNullOrWhiteSpace(saved.name) ? defaults.name : saved.name;
        actor.AnimationSourceId = sourceId;
        actor.IsPlayable = playableOverride ?? saved.playable;
        actor.NativeFacesRight = nativeFacesRightOverride
            ?? !sourceId.Equals("mattz-cat-free", StringComparison.OrdinalIgnoreCase);
        actor.Model = modelOverride ?? fallbackModel;
        actor.AnimationSet = animationOverride
            ?? ActorAnimationCatalog.Load(sourceId)
            ?? actor.AnimationSet;
        actor.Visible = saved.visible || actor.IsPlayable;
        actor.FacingRight = saved.facingRight;
        actor.ManualPlacement = saved.manualPlacement;
        actor.ShotToughness = saved.shotToughness <= 0
            ? DefaultShotToughness(actor.ActorName, defaults.shotToughness)
            : Mathf.Clamp(saved.shotToughness, 1, 9);
        actor.RadarRangeUnits = saved.radarRangeUnits <= 0
            ? DefaultRadarRange(actor.ActorName, defaults.radarRangeUnits)
            : Mathf.Clamp(saved.radarRangeUnits, 6f, 90f);
        actor.AiMode = Enum.TryParse(saved.aiMode, out ActorAiMode aiMode) ? aiMode : ActorAiMode.Default;
        actor.TextAware = saved.textAware;
        actor.CanFireProjectiles = saved.canFireProjectiles
            ?? DefaultCanFire(actor.ActorName, defaults.canFireProjectiles ?? false);
        actor.ProjectileCardId = saved.projectileCardId;
        actor.EffectCardId = saved.effectCardId;
        actor.ActorTint = string.IsNullOrWhiteSpace(saved.tint) ? Colors.White : new Color("#" + saved.tint);
        actor.ActorOpacity = saved.opacity <= 0 ? 1f : Mathf.Clamp(saved.opacity, 0.1f, 1f);
        actor.ShadowEnabled = saved.shadowEnabled;
        actor.AmbientTarget = Enum.TryParse(saved.ambientTarget, out AmbientTargetMode ambientTarget)
            ? ambientTarget
            : AmbientTargetMode.Observe;
        actor.LaserOffsetDistance = saved.laserOffsetDistance <= 0
            ? 140f
            : Mathf.Clamp(saved.laserOffsetDistance, 20f, 600f);
        actor.LaserOffsetAngleDegrees = Mathf.Clamp(saved.laserOffsetAngleDegrees, -180f, 180f);
        actor.BashText = saved.bashText;
        actor.WanderWhenIdle = saved.wanderWhenIdle;
        actor.NapWhenIdle = saved.napWhenIdle;
        actor.MotionState = Enum.TryParse(saved.motionState, out ActorMotionState motionState)
            ? motionState
            : ActorMotionState.Idle;
        actor.Position = new Vector2(saved.x, saved.y);
        actor.Size = new Vector2(saved.width, saved.height);
        actor.CustomMinimumSize = actor.Size;
        actor.HomePosition = homePositionOverride ?? actor.Position;
        actor.QueueRedraw();
    }

    private static int DefaultShotToughness(string actorName, int sourceDefault)
    {
        if (actorName.Contains("Boss", StringComparison.OrdinalIgnoreCase)) return 4;
        if (actorName.Contains("Dragon", StringComparison.OrdinalIgnoreCase)
            || actorName.Contains("Fleet", StringComparison.OrdinalIgnoreCase)) return 2;
        return sourceDefault;
    }

    private static float DefaultRadarRange(string actorName, float sourceDefault)
    {
        if (actorName.Contains("Boss", StringComparison.OrdinalIgnoreCase)) return 55f;
        if (actorName.Contains("Dragon", StringComparison.OrdinalIgnoreCase)
            || actorName.Contains("Ship", StringComparison.OrdinalIgnoreCase)
            || actorName.Contains("Fleet", StringComparison.OrdinalIgnoreCase)
            || actorName.Contains("Guard", StringComparison.OrdinalIgnoreCase)) return 42f;
        if (actorName.Contains("Shooter", StringComparison.OrdinalIgnoreCase)
            || actorName.Contains("Orange", StringComparison.OrdinalIgnoreCase)) return 34f;
        return sourceDefault;
    }

    private static bool DefaultCanFire(string actorName, bool sourceDefault)
        => sourceDefault
            || actorName.Contains("Shooter", StringComparison.OrdinalIgnoreCase)
            || actorName.Contains("Guard", StringComparison.OrdinalIgnoreCase)
            || actorName.Contains("Dragon", StringComparison.OrdinalIgnoreCase)
            || actorName.Contains("Fleet", StringComparison.OrdinalIgnoreCase)
            || actorName.Contains("Boss", StringComparison.OrdinalIgnoreCase);
}

public static class ActorAnimationCatalog
{
    public static SpriteAnimationSet? Load(string sourceId)
        => sourceId switch
        {
            "stickman-v0.1" => SpriteAnimationSet.TryLoadStickman(),
            "stickman-v0.2" => SpriteAnimationSet.TryLoadStickmanV2(),
            "8-bit-dungeon-runner" => SpriteAnimationSet.TryLoadDungeonRunner(),
            "knight-player" => SpriteAnimationSet.TryLoadKnight(),
            "mattz-cat-free" => SpriteAnimationSet.TryLoadMattzCat(),
            "sunny-dragon-fly" => SpriteAnimationSet.TryLoadSunnyDragon(),
            "tgc-player" => SpriteAnimationSet.TryLoadGameCreatorPlayer(),
            "tgc-orange-worker" => SpriteAnimationSet.TryLoadTgcOrangeWorker(),
            "tgc-red-runner" => SpriteAnimationSet.TryLoadTgcRedRunner(),
            "tgc-blue-guard" => SpriteAnimationSet.TryLoadTgcBlueGuard(),
            "tgc-green-crawler" => SpriteAnimationSet.TryLoadTgcGreenCrawler(),
            "tgc-green-snake" => SpriteAnimationSet.TryLoadTgcGreenSnake(),
            "tgc-shooter-boss" => SpriteAnimationSet.TryLoadTgcShooterBoss(),
            "tgc-shooter-fleet" => SpriteAnimationSet.TryLoadTgcShooterFleet(),
            "battle-fleet-red-ship-01" => SpriteAnimationSet.TryLoadBattleFleetRedShip01(),
            _ => null
        };
}
