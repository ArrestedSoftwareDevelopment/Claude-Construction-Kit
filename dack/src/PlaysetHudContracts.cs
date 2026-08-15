namespace Dack;

/// <summary>Common lifecycle for replaceable playset telemetry projections.</summary>
public interface IPlaysetHud
{
    bool HudEditable { get; set; }
    void ResetPosition();
}

public interface IPlaysetHud<in TTelemetry> : IPlaysetHud
{
    void ApplyTelemetry(TTelemetry telemetry);
}

