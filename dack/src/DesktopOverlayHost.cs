using Godot;
using System;

namespace Dack;

/// <summary>
/// Applies and restores the native-window state used by Live Overlay 0.
/// Mouse passthrough is deliberately enabled last and disabled first.
/// </summary>
public sealed class DesktopOverlayHost : IOverlayWindowHost
{
    private readonly Func<Window> _rootProvider;
    private Window.ModeEnum _mode;
    private Vector2I _position;
    private Vector2I _size;
    private int _screen;
    private bool _transparent;
    private bool _transparentBackground;
    private bool _borderless;
    private bool _alwaysOnTop;
    private bool _unfocusable;
    private bool _mousePassthrough;
    private bool _excludeFromCapture;
    private bool _snapshotTaken;
    private bool _active;

    public bool IsActive => _active;
    public OverlayWindowPlacement Placement => new(
        OverlayScreen,
        new DesktopPixelRect(ScreenPosition.X, ScreenPosition.Y, ScreenSize.X, ScreenSize.Y),
        new DesktopPixelRect(UsableScreenRect.Position.X, UsableScreenRect.Position.Y, UsableScreenRect.Size.X, UsableScreenRect.Size.Y));
    public int OverlayScreen { get; private set; }
    public Vector2I ScreenPosition { get; private set; }
    public Vector2I ScreenSize { get; private set; }
    public Rect2I UsableScreenRect { get; private set; }

    public DesktopOverlayHost(Func<Window> rootProvider)
    {
        _rootProvider = rootProvider ?? throw new ArgumentNullException(nameof(rootProvider));
    }

    public bool TryEnter(int requestedScreen, out string error)
    {
        Window root = _rootProvider();
        error = "";
        if (_active)
            return true;
        if (!DisplayServer.IsWindowTransparencyAvailable())
        {
            error = "This display driver does not provide transparent windows.";
            return false;
        }

        int screenCount = DisplayServer.GetScreenCount();
        if (screenCount <= 0)
        {
            error = "No desktop display was reported.";
            return false;
        }

        OverlayScreen = Math.Clamp(requestedScreen, 0, screenCount - 1);
        ScreenPosition = DisplayServer.ScreenGetPosition(OverlayScreen);
        ScreenSize = DisplayServer.ScreenGetSize(OverlayScreen);
        UsableScreenRect = DisplayServer.ScreenGetUsableRect(OverlayScreen);

        _mode = root.Mode;
        _position = root.Position;
        _size = root.Size;
        _screen = root.CurrentScreen;
        _transparent = root.Transparent;
        _transparentBackground = root.TransparentBg;
        _borderless = root.Borderless;
        _alwaysOnTop = root.AlwaysOnTop;
        _unfocusable = root.Unfocusable;
        _mousePassthrough = root.MousePassthrough;
        _excludeFromCapture = root.ExcludeFromCapture;
        _snapshotTaken = true;

        try
        {
            root.MousePassthrough = false;
            root.Mode = Window.ModeEnum.Windowed;
            root.CurrentScreen = OverlayScreen;
            root.Position = ScreenPosition;
            root.Size = ScreenSize;
            root.TransparentBg = true;
            root.Transparent = true;
            root.Borderless = true;
            root.AlwaysOnTop = true;
            root.Unfocusable = true;
            root.ExcludeFromCapture = true;
            root.MousePassthrough = true;
            _active = true;
            return true;
        }
        catch (Exception exception)
        {
            error = $"The desktop overlay could not be activated: {exception.Message}";
            Restore();
            return false;
        }
    }

    public void Restore()
    {
        Window root = _rootProvider();
        // Fail safe: restore pointer access before doing anything else.
        root.MousePassthrough = false;
        if (!_snapshotTaken)
            return;

        root.Transparent = _transparent;
        root.TransparentBg = _transparentBackground;
        root.Borderless = _borderless;
        root.AlwaysOnTop = _alwaysOnTop;
        root.Unfocusable = _unfocusable;
        root.ExcludeFromCapture = _excludeFromCapture;
        root.CurrentScreen = Math.Clamp(_screen, 0, Math.Max(0, DisplayServer.GetScreenCount() - 1));
        root.Position = _position;
        root.Size = _size;
        root.Mode = _mode;
        root.MousePassthrough = _mousePassthrough;
        _active = false;
        _snapshotTaken = false;
    }

    public bool SetInteractionMode(bool enabled)
    {
        Window root = _rootProvider();
        if (!_active)
            return false;

        if (enabled)
        {
            root.MousePassthrough = false;
            root.Unfocusable = false;
            root.GrabFocus();
        }
        else
        {
            root.Unfocusable = true;
            root.MousePassthrough = true;
        }

        return true;
    }
}
