using Godot;

namespace Dack;

/// <summary>One frame of desired platformer actions, independent of their source.</summary>
public readonly record struct PlatformerIntent(
    float Horizontal,
    float Vertical,
    bool JumpPressed,
    bool FirePressed);

public interface IPlatformerIntentSource
{
    PlatformerIntent ReadIntent();
}

/// <summary>Godot keyboard binding adapter. AI and replay can provide the same intent contract.</summary>
public sealed class GodotPlatformerIntentSource : IPlatformerIntentSource
{
    public PlatformerIntent ReadIntent()
        => new(
            Input.GetAxis("dack_left", "dack_right"),
            Input.GetAxis("dack_up", "dack_down"),
            Input.IsActionJustPressed("dack_jump"),
            Input.IsActionJustPressed("dack_shoot"));
}

public readonly record struct PlatformerLocomotionTuning(
    float MaxSpeedUnits,
    float AccelerationUnits,
    float FrictionUnits,
    float GravityUnits,
    float JumpSpeedUnits,
    float ClimbSpeedUnits,
    float TextCrawlSpeedUnits,
    float LadderAlignSpeedUnits,
    bool ImmediateHorizontal)
{
    public static PlatformerLocomotionTuning PlayerDefault => new(
        16f, 70f, 78f, 58f, 24f, 11f, 6f, 18f, false);

    public static PlatformerLocomotionTuning GroundEnemy(float patrolSpeedUnits) => new(
        patrolSpeedUnits, 70f, 78f, 58f, 0f, 8f, 5f, 14f, true);
}

public readonly record struct PlatformerLocomotionContext(
    Vector2 Position,
    Vector2 Velocity,
    Vector2 ActorSize,
    Rect2 PlayBounds,
    float MotionUnit,
    float GravityScale,
    bool OnGround,
    bool OnLadder,
    bool OnPlacedLadder,
    float LadderCenterX,
    bool OnTextClimbSurface,
    Vector2 SlideVelocity,
    Vector2 ConveyorVelocity,
    bool FacingRight,
    PlatformerLocomotionTuning Tuning);

public readonly record struct PlatformerLocomotionResult(
    Vector2 ProposedPosition,
    Vector2 Velocity,
    bool FacingRight,
    bool IsClimbing,
    bool CrawlingText,
    bool JumpStarted);

/// <summary>
/// Deterministic side-view movement rules. It proposes motion but deliberately
/// does not resolve document/world collisions; the playfield owns that geometry.
/// </summary>
public static class PlatformerLocomotion
{
    public static PlatformerLocomotionResult Step(
        PlatformerIntent intent,
        PlatformerLocomotionContext context,
        float delta)
    {
        float dt = Mathf.Max(0, delta);
        float motionUnit = Mathf.Max(context.MotionUnit, 10f);
        PlatformerLocomotionTuning tuning = context.Tuning;
        float maxSpeed = motionUnit * tuning.MaxSpeedUnits;
        float acceleration = motionUnit * tuning.AccelerationUnits;
        float friction = motionUnit * tuning.FrictionUnits;
        float gravity = motionUnit * tuning.GravityUnits * context.GravityScale;
        float jumpSpeed = motionUnit * tuning.JumpSpeedUnits;
        Vector2 velocity = context.Velocity;
        bool facingRight = Mathf.IsZeroApprox(intent.Horizontal)
            ? context.FacingRight
            : intent.Horizontal > 0;

        if (tuning.ImmediateHorizontal)
            velocity.X = intent.Horizontal * maxSpeed;
        else if (!Mathf.IsZeroApprox(intent.Horizontal))
            velocity.X = Mathf.MoveToward(velocity.X, intent.Horizontal * maxSpeed, acceleration * dt);
        else
            velocity.X = Mathf.MoveToward(velocity.X, 0, friction * dt);

        bool verticalIntent = !Mathf.IsZeroApprox(intent.Vertical);
        bool crawlingText = context.OnTextClimbSurface && verticalIntent;
        bool climbing = context.OnLadder && verticalIntent;
        bool jumpStarted = false;
        if (climbing)
        {
            velocity.Y = intent.Vertical * motionUnit * tuning.ClimbSpeedUnits;
            if (crawlingText)
                velocity.X = Mathf.MoveToward(velocity.X, intent.Horizontal * motionUnit * tuning.TextCrawlSpeedUnits, acceleration * 0.5f * dt);
        }
        else
        {
            if (intent.JumpPressed && (context.OnGround || context.OnLadder))
            {
                velocity.Y = -jumpSpeed;
                jumpStarted = true;
            }
            velocity.Y += gravity * dt;
        }

        if (context.SlideVelocity != Vector2.Zero)
        {
            velocity.X = Mathf.MoveToward(
                velocity.X,
                context.SlideVelocity.X,
                Mathf.Abs(context.SlideVelocity.X) * 5f * dt + motionUnit * 16f * dt);
            if (context.SlideVelocity.Y > 0)
            {
                velocity.Y = Mathf.MoveToward(
                    velocity.Y,
                    context.SlideVelocity.Y,
                    Mathf.Abs(context.SlideVelocity.Y) * 3f * dt + motionUnit * 18f * dt);
            }
        }

        if (context.ConveyorVelocity != Vector2.Zero)
        {
            velocity += context.ConveyorVelocity * dt;
            if (context.ConveyorVelocity.Y < 0)
                velocity.Y = Mathf.Min(velocity.Y, context.ConveyorVelocity.Y * 0.18f);
        }

        Vector2 proposed = context.Position;
        if (context.OnPlacedLadder && verticalIntent)
        {
            float ladderAlignedX = context.LadderCenterX - context.ActorSize.X * 0.5f;
            proposed.X = Mathf.MoveToward(proposed.X, ladderAlignedX, motionUnit * tuning.LadderAlignSpeedUnits * dt);
            velocity.X = Mathf.MoveToward(velocity.X, 0f, friction * 1.5f * dt);
        }

        proposed.X += velocity.X * dt;
        proposed.X = Mathf.Clamp(
            proposed.X,
            context.PlayBounds.Position.X,
            Mathf.Max(context.PlayBounds.Position.X, context.PlayBounds.End.X - context.ActorSize.X));
        proposed.Y += velocity.Y * dt;

        return new PlatformerLocomotionResult(
            proposed,
            velocity,
            facingRight,
            climbing,
            crawlingText,
            jumpStarted);
    }
}
