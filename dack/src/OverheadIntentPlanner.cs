using Godot;

namespace Dack;

public readonly record struct OverheadIntentContext(
    Vector2 Position,
    Vector2 HomePosition,
    Vector2 TargetPosition,
    float Heading,
    float MotionUnit,
    ActorAiMode AiMode,
    OverheadPerceptionProfile Perception,
    int StableIndex);

public static class OverheadIntentPlanner
{
    public static OverheadIntent Plan(OverheadIntentContext context)
    {
        Vector2 toTarget = context.TargetPosition - context.Position;
        Vector2 toHome = context.HomePosition - context.Position;
        bool perceived = context.Perception.CanPerceive(context.Position, context.Heading, context.TargetPosition, context.MotionUnit);
        Vector2 desired = context.AiMode switch
        {
            ActorAiMode.Stationary => Vector2.Zero,
            ActorAiMode.Flee when perceived => -toTarget.Normalized(),
            ActorAiMode.TrackPlayer when perceived => toTarget.Normalized(),
            ActorAiMode.Horde when perceived => HordeVector(toTarget, context.StableIndex),
            ActorAiMode.Defend when perceived && toTarget.Length() < context.Perception.RangeUnits * context.MotionUnit => toTarget.Normalized(),
            ActorAiMode.Defend => toHome.LengthSquared() > context.MotionUnit * context.MotionUnit ? toHome.Normalized() : Vector2.Zero,
            ActorAiMode.Flying when perceived => toTarget.Normalized(),
            _ => PatrolVector(context)
        };
        Vector2 aim = perceived && toTarget.LengthSquared() > 0.001f ? toTarget.Normalized() : Vector2.Right.Rotated(context.Heading);
        return new OverheadIntent(desired, aim, perceived);
    }

    private static Vector2 PatrolVector(OverheadIntentContext context)
    {
        Vector2 radial = context.Position - context.HomePosition;
        if (radial.Length() > context.MotionUnit * 10f)
            return -radial.Normalized();
        float phase = context.StableIndex * 1.618f;
        return new Vector2(Mathf.Cos(phase), Mathf.Sin(phase)).Normalized();
    }

    private static Vector2 HordeVector(Vector2 toTarget, int stableIndex)
    {
        if (toTarget.LengthSquared() < 0.001f)
            return Vector2.Zero;
        Vector2 seek = toTarget.Normalized();
        float flank = ((stableIndex % 3) - 1) * 0.32f;
        return (seek + seek.Orthogonal() * flank).Normalized();
    }
}
