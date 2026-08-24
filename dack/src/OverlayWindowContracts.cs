namespace Dack;

public readonly record struct DesktopPixelRect(int X, int Y, int Width, int Height)
{
    public bool IsValid => Width > 0 && Height > 0;
}

public readonly record struct OverlayWindowPlacement(
    int Screen,
    DesktopPixelRect Bounds,
    DesktopPixelRect UsableBounds);

/// <summary>
/// Native overlay-window capability boundary. The contract deliberately uses
/// physical-pixel records rather than Godot vectors or Windows handles so the
/// application coordinator remains independent of either adapter.
/// </summary>
public interface IOverlayWindowHost
{
    bool IsActive { get; }
    OverlayWindowPlacement Placement { get; }
    bool TryEnter(int requestedScreen, out string error);
    bool SetInteractionMode(bool enabled);
    void Restore();
}
