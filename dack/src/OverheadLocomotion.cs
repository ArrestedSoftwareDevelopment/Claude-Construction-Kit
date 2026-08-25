using Godot;

namespace Dack;

public readonly record struct OverheadIntent(Vector2 Move, Vector2 Aim, bool FirePressed);

public readonly record struct OverheadLocomotionContext(
    Vector2 Position,
    Vector2 Velocity,
    float Heading,
    Vector2 ActorSize,
    Rect2 PlayBounds,
    float MotionUnit,
    OverheadMovementProfile Profile);

public readonly record struct OverheadLocomotionResult(
    Vector2 Position,
    Vector2 Velocity,
    float Heading,
    bool Moving);

/// <summary>Deterministic top-down movement shared by keyboard, AI, replay, and autopilot.</summary>
public static class OverheadLocomotion
{
    public static OverheadLocomotionResult Step(OverheadIntent intent, OverheadLocomotionContext context, float delta)
    {
        float dt = Mathf.Max(0f, delta);
        float unit = Mathf.Max(1f, context.MotionUnit);
        OverheadMovementProfile p = context.Profile;
        Vector2 move = intent.Move.LimitLength(1f);
        Vector2 velocity = context.Velocity;
        float heading = context.Heading;
        float maxSpeed = unit * Mathf.Max(0f, p.MaxSpeedUnits);
        float acceleration = unit * Mathf.Max(0f, p.AccelerationUnits);
        float drag = unit * Mathf.Max(0f, p.DragUnits);

        switch (p.Model)
        {
            case OverheadMovementModel.Stationary:
                velocity = velocity.MoveToward(Vector2.Zero, drag * dt);
                break;
            case OverheadMovementModel.TankSteer:
            {
                heading += move.X * p.TurnRateRadians * dt;
                float drive = -move.Y;
                float speedFactor = drive < 0f ? p.ReverseSpeedFactor : 1f;
                Vector2 desired = Vector2.Right.Rotated(heading) * drive * maxSpeed * speedFactor;
                velocity = velocity.MoveToward(desired, (Mathf.IsZeroApprox(drive) ? drag : acceleration) * dt);
                break;
            }
            case OverheadMovementModel.ForwardFlight:
            {
                float steering = Mathf.Abs(move.X) > 0.01f ? move.X : move.Y;
                heading += steering * p.TurnRateRadians * dt;
                float throttle = Mathf.Clamp(-move.Y, 0f, 1f);
                float forwardFactor = Mathf.Max(p.MinimumForwardSpeedFactor, throttle);
                Vector2 desired = Vector2.Right.Rotated(heading) * maxSpeed * forwardFactor;
                velocity = velocity.MoveToward(desired, acceleration * dt);
                break;
            }
            case OverheadMovementModel.RotateThrustCoast:
            {
                heading += move.X * p.TurnRateRadians * dt;
                float thrust = Mathf.Clamp(-move.Y, 0f, 1f);
                velocity += Vector2.Right.Rotated(heading) * acceleration * thrust * dt;
                velocity = velocity.LimitLength(maxSpeed);
                velocity = velocity.MoveToward(Vector2.Zero, drag * dt);
                break;
            }
            default:
            {
                float modelDrag = p.Model == OverheadMovementModel.Hover ? drag : Mathf.Max(drag, acceleration * 0.5f);
                velocity = move.LengthSquared() > 0.001f
                    ? velocity.MoveToward(move * maxSpeed, acceleration * dt)
                    : velocity.MoveToward(Vector2.Zero, modelDrag * dt);
                if (velocity.LengthSquared() > 0.001f)
                    heading = velocity.Angle();
                break;
            }
        }

        Vector2 position = context.Position + velocity * dt;
        Vector2 minimum = context.PlayBounds.Position;
        Vector2 maximum = context.PlayBounds.End - context.ActorSize;
        position = new Vector2(
            Mathf.Clamp(position.X, minimum.X, Mathf.Max(minimum.X, maximum.X)),
            Mathf.Clamp(position.Y, minimum.Y, Mathf.Max(minimum.Y, maximum.Y)));
        if (!position.IsEqualApprox(context.Position + velocity * dt))
            velocity = new Vector2(
                Mathf.IsEqualApprox(position.X, minimum.X) || Mathf.IsEqualApprox(position.X, Mathf.Max(minimum.X, maximum.X)) ? 0f : velocity.X,
                Mathf.IsEqualApprox(position.Y, minimum.Y) || Mathf.IsEqualApprox(position.Y, Mathf.Max(minimum.Y, maximum.Y)) ? 0f : velocity.Y);
        return new OverheadLocomotionResult(position, velocity, heading, velocity.LengthSquared() > unit * unit * 0.04f);
    }
}
