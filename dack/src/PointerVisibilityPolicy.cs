namespace Dack;

public readonly record struct PointerVisibilityContext(
    bool ApplicationFocused,
    bool BossActive,
    bool EditorMode,
    bool LaunchActive,
    bool DesktopParked,
    bool InteractiveSurfaceVisible,
    bool DesktopOverlayInteraction,
    bool GameplayPointerRequested);

/// <summary>
/// One fail-visible decision for the system pointer. Only focused, unobstructed,
/// keyboard-driven gameplay is allowed to hide it.
/// </summary>
public static class PointerVisibilityPolicy
{
    public static bool ShouldShow(PointerVisibilityContext context)
        => !context.ApplicationFocused
            || context.BossActive
            || context.EditorMode
            || context.LaunchActive
            || context.DesktopParked
            || context.InteractiveSurfaceVisible
            || context.DesktopOverlayInteraction
            || context.GameplayPointerRequested;
}
