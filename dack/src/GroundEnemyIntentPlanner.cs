using Godot;

namespace Dack;

public readonly record struct GroundEnemyIntentContext(
    ActorAiMode Mode,
    Vector2 EnemyPosition,
    Vector2 EnemySize,
    Vector2 HomePosition,
    Vector2 PlayerPosition,
    Vector2 PlayerSize,
    bool FacingRight,
    float PreviousDirection,
    bool PlayerInRadar,
    bool DefaultTracksPlayer,
    bool OnLadder,
    float MotionUnit);

public readonly record struct GroundEnemyIntentDecision(
    PlatformerIntent Intent,
    float Direction,
    float PatrolRangeUnits,
    float PatrolSpeedUnits,
    bool TracksPlayer);

/// <summary>
/// Pure ground-enemy decision layer. It chooses intent and role tuning but has
/// no actor, input, collision, or scene-tree authority.
/// </summary>
public static class GroundEnemyIntentPlanner
{
    public static GroundEnemyIntentDecision Plan(GroundEnemyIntentContext context)
    {
        float direction = !Mathf.IsZeroApprox(context.PreviousDirection)
            ? Mathf.Sign(context.PreviousDirection)
            : context.FacingRight ? 1f : -1f;
        float patrolRangeUnits = context.Mode == ActorAiMode.Defend ? 6f : 11f;
        float patrolSpeedUnits = context.Mode == ActorAiMode.Horde ? 7.2f : 5.2f;
        float patrolRange = Mathf.Max(context.MotionUnit, 10f) * patrolRangeUnits;
        bool tracksPlayer = TracksPlayer(context.Mode, context.DefaultTracksPlayer);

        if (context.Mode == ActorAiMode.Flee && context.PlayerInRadar)
            direction = context.PlayerPosition.X >= context.EnemyPosition.X ? -1f : 1f;
        else if (tracksPlayer && context.PlayerInRadar)
            direction = context.PlayerPosition.X >= context.EnemyPosition.X ? 1f : -1f;
        else if (context.EnemyPosition.X < context.HomePosition.X - patrolRange)
            direction = 1f;
        else if (context.EnemyPosition.X > context.HomePosition.X + patrolRange)
            direction = -1f;

        float vertical = 0f;
        if (context.OnLadder && tracksPlayer && context.PlayerInRadar)
        {
            float enemyCenterY = context.EnemyPosition.Y + context.EnemySize.Y * 0.5f;
            float playerCenterY = context.PlayerPosition.Y + context.PlayerSize.Y * 0.5f;
            float separation = playerCenterY - enemyCenterY;
            if (Mathf.Abs(separation) > Mathf.Max(context.MotionUnit, 10f) * 1.25f)
                vertical = Mathf.Sign(separation);
        }

        return new GroundEnemyIntentDecision(
            new PlatformerIntent(direction, vertical, false, false),
            direction,
            patrolRangeUnits,
            patrolSpeedUnits,
            tracksPlayer);
    }

    public static bool TracksPlayer(ActorAiMode mode, bool defaultTracksPlayer)
        => mode switch
        {
            ActorAiMode.TrackPlayer or ActorAiMode.Defend or ActorAiMode.Horde
                or ActorAiMode.Flying or ActorAiMode.Stationary => true,
            ActorAiMode.Patrol or ActorAiMode.Flee => false,
            _ => defaultTracksPlayer
        };
}
