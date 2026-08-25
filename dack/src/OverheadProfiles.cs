using Godot;
using System;

namespace Dack;

public enum OverheadMovementModel
{
    Stationary,
    FreeEightWay,
    TankSteer,
    Hover,
    ForwardFlight,
    RotateThrustCoast
}

public enum OverheadAltitude
{
    Ground,
    Surface,
    LowAir,
    HighAir,
    Orbit,
    Submerged,
    Underground,
    UiOverlay
}

public enum OverheadPerceptionMode
{
    Blind,
    Proximity,
    ViewCone,
    LineOfSight,
    Radar,
    SoundEvent,
    TextKeyword
}

public enum OverheadDocumentInteraction
{
    None,
    SolidText,
    PlowThroughText,
    CollectText,
    RecolorText,
    RedactText,
    ThrowLetters,
    DeformRegion
}

public readonly record struct OverheadMovementProfile(
    OverheadMovementModel Model,
    float MaxSpeedUnits,
    float AccelerationUnits,
    float DragUnits,
    float TurnRateRadians,
    float ReverseSpeedFactor,
    float MinimumForwardSpeedFactor)
{
    public static OverheadMovementProfile FreeEightWay => new(OverheadMovementModel.FreeEightWay, 23f, 88f, 62f, 0f, 1f, 0f);
    public static OverheadMovementProfile Tank => new(OverheadMovementModel.TankSteer, 15f, 50f, 48f, 3.2f, 0.55f, 0f);
    public static OverheadMovementProfile Hover => new(OverheadMovementModel.Hover, 18f, 38f, 12f, 5f, 1f, 0f);
    public static OverheadMovementProfile ForwardFlight => new(OverheadMovementModel.ForwardFlight, 25f, 42f, 8f, 2.8f, 0f, 0.35f);
    public static OverheadMovementProfile Thrust => new(OverheadMovementModel.RotateThrustCoast, 28f, 34f, 2.2f, 3.4f, 0f, 0f);
    public static OverheadMovementProfile Stationary => new(OverheadMovementModel.Stationary, 0f, 0f, 80f, 0f, 0f, 0f);

    public static OverheadMovementProfile For(OverheadMovementModel model) => model switch
    {
        OverheadMovementModel.Stationary => Stationary,
        OverheadMovementModel.TankSteer => Tank,
        OverheadMovementModel.Hover => Hover,
        OverheadMovementModel.ForwardFlight => ForwardFlight,
        OverheadMovementModel.RotateThrustCoast => Thrust,
        _ => FreeEightWay
    };
}

public readonly record struct OverheadPerceptionProfile(
    OverheadPerceptionMode Mode,
    float RangeUnits,
    float ViewAngleRadians)
{
    public bool CanPerceive(Vector2 observer, float heading, Vector2 target, float motionUnit)
    {
        if (Mode == OverheadPerceptionMode.Blind)
            return false;
        Vector2 offset = target - observer;
        float range = Mathf.Max(0f, RangeUnits) * Mathf.Max(1f, motionUnit);
        if (offset.LengthSquared() > range * range)
            return false;
        if (Mode != OverheadPerceptionMode.ViewCone || offset.LengthSquared() < 0.001f)
            return true;
        Vector2 forward = Vector2.Right.Rotated(heading);
        return Mathf.Abs(forward.AngleTo(offset.Normalized())) <= Mathf.Max(0.05f, ViewAngleRadians) * 0.5f;
    }
}

public readonly record struct OverheadHealthProfile(int HitPoints, int ContactDamage, bool Invulnerable)
{
    public OverheadHealthProfile Normalized() => this with
    {
        HitPoints = Math.Clamp(HitPoints, 1, 99),
        ContactDamage = Math.Clamp(ContactDamage, 0, 9)
    };
}

public readonly record struct OverheadWeaponProfile(
    string ProjectileCardId,
    float CooldownSeconds,
    float RangeUnits,
    int Damage,
    int BurstSize)
{
    public OverheadWeaponProfile Normalized() => this with
    {
        CooldownSeconds = Mathf.Clamp(CooldownSeconds, 0.08f, 30f),
        RangeUnits = Mathf.Clamp(RangeUnits, 0f, 200f),
        Damage = Math.Clamp(Damage, 1, 9),
        BurstSize = Math.Clamp(BurstSize, 1, 10)
    };
}

public readonly record struct OverheadSpawnProfile(float IntervalSeconds, int BurstSize, int MaximumActive)
{
    public OverheadSpawnProfile Normalized() => this with
    {
        IntervalSeconds = Mathf.Clamp(IntervalSeconds, 1f, 10f),
        BurstSize = Math.Clamp(BurstSize, 1, 10),
        MaximumActive = Math.Clamp(MaximumActive, 1, 10)
    };
}

public readonly record struct OverheadActorProfile(
    string Id,
    OverheadMovementProfile Movement,
    OverheadAltitude Altitude,
    OverheadPerceptionProfile Perception,
    OverheadHealthProfile Health,
    OverheadWeaponProfile? Weapon,
    OverheadDocumentInteraction DocumentInteraction)
{
    public bool CanPhysicallyCollideWith(OverheadActorProfile other)
    {
        if (Altitude == OverheadAltitude.UiOverlay || other.Altitude == OverheadAltitude.UiOverlay)
            return false;
        if (Altitude == other.Altitude)
            return true;
        bool thisAir = Altitude is OverheadAltitude.LowAir or OverheadAltitude.HighAir;
        bool otherAir = other.Altitude is OverheadAltitude.LowAir or OverheadAltitude.HighAir;
        return thisAir && otherAir;
    }
}

/// <summary>Behavior defaults for the Document Fleet starter shelf. Art remains replaceable.</summary>
public static class OverheadProfileLibrary
{
    private static readonly OverheadWeaponProfile StandardShot = new("document-fleet-shot", 0.85f, 34f, 1, 1);

    public static OverheadActorProfile Player(OverheadMovementModel model) => new(
        "caret-interceptor",
        OverheadMovementProfile.For(model),
        OverheadAltitude.Surface,
        new OverheadPerceptionProfile(OverheadPerceptionMode.Radar, 42f, Mathf.Tau),
        new OverheadHealthProfile(3, 0, false),
        StandardShot,
        OverheadDocumentInteraction.SolidText);

    public static OverheadActorProfile ForEnemy(ActorView actor)
    {
        OverheadMovementModel movement = actor.AiMode switch
        {
            ActorAiMode.Stationary => OverheadMovementModel.Stationary,
            ActorAiMode.Defend => OverheadMovementModel.TankSteer,
            ActorAiMode.Flying => OverheadMovementModel.Hover,
            ActorAiMode.Horde or ActorAiMode.Flee => OverheadMovementModel.FreeEightWay,
            _ when IsLikelyAircraft(actor) => OverheadMovementModel.ForwardFlight,
            _ => OverheadMovementModel.TankSteer
        };
        OverheadAltitude altitude = movement is OverheadMovementModel.Hover or OverheadMovementModel.ForwardFlight
            ? OverheadAltitude.LowAir
            : OverheadAltitude.Surface;
        OverheadWeaponProfile? weapon = actor.CanFireProjectiles
            ? StandardShot with { RangeUnits = Mathf.Clamp(actor.RadarRangeUnits, 6f, 80f), Damage = Math.Clamp(actor.ShotToughness, 1, 9) }
            : null;
        return new OverheadActorProfile(
            actor.ActorName,
            OverheadMovementProfile.For(movement),
            altitude,
            new OverheadPerceptionProfile(OverheadPerceptionMode.Radar, Mathf.Clamp(actor.RadarRangeUnits, 6f, 80f), Mathf.Tau),
            new OverheadHealthProfile(Math.Clamp(actor.ShotToughness, 1, 9), 1, false),
            weapon,
            actor.TextAware ? OverheadDocumentInteraction.SolidText : OverheadDocumentInteraction.None);
    }

    private static bool IsLikelyAircraft(ActorView actor)
    {
        string name = actor.ActorName.ToLowerInvariant();
        return name.Contains("ship") || name.Contains("plane") || name.Contains("jet") || name.Contains("drone") || name.Contains("dragon");
    }
}
