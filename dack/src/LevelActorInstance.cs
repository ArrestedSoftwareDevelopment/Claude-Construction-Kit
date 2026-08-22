using System;

namespace Dack;

/// <summary>
/// Canonical authored actor representation: stable identity and placement plus
/// a sparse patch over an immutable source Card. LevelActor remains the v1
/// expanded compatibility projection consumed by the current scene adapter.
/// </summary>
public sealed class LevelActorInstance
{
    public int index { get; set; }
    public string entityId { get; set; } = "";
    public string baseCardId { get; set; } = "";
    public int baseCardVersion { get; set; } = 1;
    public bool playable { get; set; }
    public float x { get; set; }
    public float y { get; set; }
    public float width { get; set; }
    public float height { get; set; }
    public LevelActorOverridePatch overrides { get; set; } = new();

    public static LevelActorInstance FromResolved(LevelActor actor)
    {
        string sourceId = string.IsNullOrWhiteSpace(actor.animationSourceId)
            ? actor.animationSource
            : actor.animationSourceId;
        LevelActor defaults = LevelActorCardDefaults.Resolve(sourceId, actor.playable);
        return new LevelActorInstance
        {
            index = actor.index,
            entityId = actor.entityId,
            baseCardId = sourceId,
            playable = actor.playable,
            x = actor.x,
            y = actor.y,
            width = actor.width,
            height = actor.height,
            overrides = LevelActorOverridePatch.Between(defaults, actor)
        };
    }

    public LevelActor ToResolved()
    {
        LevelActor actor = LevelActorCardDefaults.Resolve(baseCardId, playable);
        actor.index = index;
        actor.entityId = entityId;
        actor.animationSourceId = baseCardId;
        actor.animationSource = baseCardId;
        actor.playable = playable;
        actor.x = x;
        actor.y = y;
        actor.width = width;
        actor.height = height;
        overrides.ApplyTo(actor);
        return actor;
    }
}

public sealed class LevelActorOverridePatch
{
    public string? name { get; set; }
    public string? motionState { get; set; }
    public bool? visible { get; set; }
    public bool? facingRight { get; set; }
    public bool? manualPlacement { get; set; }
    public int? shotToughness { get; set; }
    public float? radarRangeUnits { get; set; }
    public string? aiMode { get; set; }
    public bool? textAware { get; set; }
    public bool? canFireProjectiles { get; set; }
    public string? projectileCardId { get; set; }
    public string? effectCardId { get; set; }
    public string? tint { get; set; }
    public float? opacity { get; set; }
    public bool? shadowEnabled { get; set; }
    public string? ambientTarget { get; set; }
    public float? laserOffsetDistance { get; set; }
    public float? laserOffsetAngleDegrees { get; set; }
    public bool? bashText { get; set; }
    public bool? wanderWhenIdle { get; set; }
    public bool? napWhenIdle { get; set; }

    public static LevelActorOverridePatch Between(LevelActor defaults, LevelActor actor)
        => new()
        {
            name = Changed(actor.name, defaults.name),
            motionState = Changed(actor.motionState, defaults.motionState),
            visible = Changed(actor.visible, defaults.visible),
            facingRight = Changed(actor.facingRight, defaults.facingRight),
            manualPlacement = Changed(actor.manualPlacement, defaults.manualPlacement),
            shotToughness = Changed(actor.shotToughness, defaults.shotToughness),
            radarRangeUnits = Changed(actor.radarRangeUnits, defaults.radarRangeUnits),
            aiMode = Changed(actor.aiMode, defaults.aiMode),
            textAware = Changed(actor.textAware, defaults.textAware),
            canFireProjectiles = Changed(actor.canFireProjectiles, defaults.canFireProjectiles),
            projectileCardId = Changed(actor.projectileCardId, defaults.projectileCardId),
            effectCardId = Changed(actor.effectCardId, defaults.effectCardId),
            tint = Changed(actor.tint, defaults.tint),
            opacity = Changed(actor.opacity, defaults.opacity),
            shadowEnabled = Changed(actor.shadowEnabled, defaults.shadowEnabled),
            ambientTarget = Changed(actor.ambientTarget, defaults.ambientTarget),
            laserOffsetDistance = Changed(actor.laserOffsetDistance, defaults.laserOffsetDistance),
            laserOffsetAngleDegrees = Changed(actor.laserOffsetAngleDegrees, defaults.laserOffsetAngleDegrees),
            bashText = Changed(actor.bashText, defaults.bashText),
            wanderWhenIdle = Changed(actor.wanderWhenIdle, defaults.wanderWhenIdle),
            napWhenIdle = Changed(actor.napWhenIdle, defaults.napWhenIdle)
        };

    public void ApplyTo(LevelActor actor)
    {
        if (name is not null) actor.name = name;
        if (motionState is not null) actor.motionState = motionState;
        if (visible.HasValue) actor.visible = visible.Value;
        if (facingRight.HasValue) actor.facingRight = facingRight.Value;
        if (manualPlacement.HasValue) actor.manualPlacement = manualPlacement.Value;
        if (shotToughness.HasValue) actor.shotToughness = shotToughness.Value;
        if (radarRangeUnits.HasValue) actor.radarRangeUnits = radarRangeUnits.Value;
        if (aiMode is not null) actor.aiMode = aiMode;
        if (textAware.HasValue) actor.textAware = textAware.Value;
        if (canFireProjectiles.HasValue) actor.canFireProjectiles = canFireProjectiles.Value;
        if (projectileCardId is not null) actor.projectileCardId = projectileCardId;
        if (effectCardId is not null) actor.effectCardId = effectCardId;
        if (tint is not null) actor.tint = tint;
        if (opacity.HasValue) actor.opacity = opacity.Value;
        if (shadowEnabled.HasValue) actor.shadowEnabled = shadowEnabled.Value;
        if (ambientTarget is not null) actor.ambientTarget = ambientTarget;
        if (laserOffsetDistance.HasValue) actor.laserOffsetDistance = laserOffsetDistance.Value;
        if (laserOffsetAngleDegrees.HasValue) actor.laserOffsetAngleDegrees = laserOffsetAngleDegrees.Value;
        if (bashText.HasValue) actor.bashText = bashText.Value;
        if (wanderWhenIdle.HasValue) actor.wanderWhenIdle = wanderWhenIdle.Value;
        if (napWhenIdle.HasValue) actor.napWhenIdle = napWhenIdle.Value;
    }

    private static string? Changed(string actual, string expected)
        => string.Equals(actual, expected, StringComparison.Ordinal) ? null : actual;
    private static bool? Changed(bool actual, bool expected) => actual == expected ? null : actual;
    private static bool? Changed(bool? actual, bool? expected) => actual == expected ? null : actual;
    private static int? Changed(int actual, int expected) => actual == expected ? null : actual;
    private static float? Changed(float actual, float expected) => MathF.Abs(actual - expected) < 0.0001f ? null : actual;
}

public static class LevelActorCardDefaults
{
    public static LevelActor Resolve(string sourceId, bool playable)
    {
        string name = sourceId switch
        {
            "stickman-v0.2" => "Stickman 2.0",
            "stickman-v0.1" => "Classic Stickman",
            "tgc-player" => "TGC Player",
            "8-bit-dungeon-runner" => "Dungeon Runner",
            "knight-player" => "Knight",
            "mattz-cat-free" => "Desk Cat",
            "battle-fleet-red-ship-01" when playable => "Battle Ship Player",
            "tgc-red-runner" => "Red Runner",
            "tgc-green-crawler" => "Green Crawler",
            "tgc-green-snake" => "Green Snake",
            "tgc-orange-worker" => "Orange Shooter",
            "tgc-blue-guard" => "Blue Guard",
            "sunny-dragon-fly" => "Sunny Dragon",
            "tgc-shooter-fleet" => "Shooter Fleet",
            "tgc-shooter-boss" => "Shooter Boss",
            _ => string.IsNullOrWhiteSpace(sourceId) ? "Actor" : sourceId
        };
        ActorAiMode ai = sourceId switch
        {
            "tgc-red-runner" or "tgc-green-crawler" or "tgc-green-snake" => ActorAiMode.Patrol,
            "tgc-blue-guard" => ActorAiMode.Defend,
            "sunny-dragon-fly" or "tgc-shooter-fleet" => ActorAiMode.Flying,
            "tgc-shooter-boss" => ActorAiMode.Stationary,
            _ when !playable => ActorAiMode.TrackPlayer,
            _ => ActorAiMode.Default
        };
        bool shoots = sourceId is "tgc-orange-worker" or "tgc-blue-guard" or "sunny-dragon-fly" or "tgc-shooter-fleet" or "tgc-shooter-boss";
        int toughness = sourceId switch
        {
            "tgc-shooter-boss" => 4,
            "sunny-dragon-fly" or "tgc-shooter-fleet" => 2,
            _ => 1
        };
        float radar = sourceId switch
        {
            "tgc-shooter-boss" => 55f,
            "sunny-dragon-fly" or "tgc-shooter-fleet" or "tgc-blue-guard" => 42f,
            "tgc-orange-worker" => 34f,
            _ => 24f
        };
        return new LevelActor
        {
            name = name,
            animationSourceId = sourceId,
            animationSource = sourceId,
            motionState = ActorMotionState.Idle.ToString(),
            visible = true,
            playable = playable,
            facingRight = playable,
            manualPlacement = !playable,
            shotToughness = toughness,
            radarRangeUnits = radar,
            aiMode = ai.ToString(),
            textAware = true,
            canFireProjectiles = shoots,
            projectileCardId = "",
            effectCardId = "",
            tint = "ffffff",
            opacity = 1f,
            shadowEnabled = true,
            ambientTarget = AmbientTargetMode.Observe.ToString(),
            laserOffsetDistance = 140f,
            laserOffsetAngleDegrees = -25f,
            bashText = false,
            wanderWhenIdle = true,
            napWhenIdle = true
        };
    }
}
