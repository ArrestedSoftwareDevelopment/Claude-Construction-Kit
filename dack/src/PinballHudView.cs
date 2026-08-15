using Godot;

namespace Dack;

public readonly record struct PinballHudTelemetry(
    int Score,
    int LiveBalls,
    int BallsServed,
    string Status,
    Rect2 PlayBounds,
    bool Visible);

/// <summary>Pinball telemetry projection and movable HUD presentation.</summary>
public partial class PinballHudView : Control, IPlaysetHud<PinballHudTelemetry>
{
    private static readonly Vector2 HudSize = new(238f, 92f);
    private PinballHudTelemetry _telemetry;
    private bool _hasTelemetry;
    private bool _hudEditable;
    private bool _dragging;
    private Vector2 _dragOffset;
    private Vector2? _manualPosition;

    public bool HudEditable
    {
        get => _hudEditable;
        set
        {
            _hudEditable = value;
            MouseFilter = value ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
            if (!value)
                _dragging = false;
            QueueRedraw();
        }
    }

    public string TelemetrySummary => $"SCORE {_telemetry.Score} BALLS {_telemetry.LiveBalls}/{_telemetry.BallsServed}";

    public PinballHudView()
    {
        Name = "PinballHud";
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public void ApplyTelemetry(PinballHudTelemetry telemetry)
    {
        Visible = telemetry.Visible;
        if (_hasTelemetry && telemetry == _telemetry)
            return;
        _hasTelemetry = true;
        _telemetry = telemetry;
        QueueRedraw();
    }

    public void ResetPosition()
    {
        _manualPosition = null;
        _dragging = false;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (!_hasTelemetry || !Visible)
            return;

        Rect2 hud = GetHudRect();
        DrawRect(hud, new Color("#101820", 0.62f), true);
        DrawRect(hud, new Color("#F7F5EF", 0.55f), false, 1.2f);
        if (HudEditable)
        {
            DrawRect(hud.Grow(3f), new Color("#FF2BD6", 0.44f), false, 2f);
            DrawCircle(hud.Position + new Vector2(hud.Size.X - 12f, 12f), 4f, new Color("#FFF0A8"));
        }
        DrawString(ThemeDB.FallbackFont, hud.Position + new Vector2(12, 24), "PINBALL TEST", HorizontalAlignment.Left, hud.Size.X - 24, 15, new Color("#FFF0A8"));
        DrawString(ThemeDB.FallbackFont, hud.Position + new Vector2(12, 48), $"SCORE  {_telemetry.Score}", HorizontalAlignment.Left, hud.Size.X - 24, 13, new Color("#F7F5EF"));
        DrawString(ThemeDB.FallbackFont, hud.Position + new Vector2(12, 68), $"BALLS  {_telemetry.LiveBalls} live / {_telemetry.BallsServed} served", HorizontalAlignment.Left, hud.Size.X - 24, 12, new Color("#D9E3EA"));
        DrawString(ThemeDB.FallbackFont, hud.Position + new Vector2(12, 86), _telemetry.Status, HorizontalAlignment.Left, hud.Size.X - 24, 12, new Color("#5CB8FF"));
    }

    public override void _GuiInput(InputEvent inputEvent)
    {
        if (!HudEditable)
            return;

        if (inputEvent is InputEventMouseButton button && button.ButtonIndex == MouseButton.Left)
        {
            Rect2 hud = GetHudRect();
            if (button.Pressed && hud.Grow(6f).HasPoint(button.Position))
            {
                _dragging = true;
                _dragOffset = button.Position - hud.Position;
                AcceptEvent();
            }
            else if (!button.Pressed && _dragging)
            {
                _dragging = false;
                AcceptEvent();
            }
        }
        else if (inputEvent is InputEventMouseMotion motion && _dragging)
        {
            _manualPosition = ClampPosition(motion.Position - _dragOffset);
            QueueRedraw();
            AcceptEvent();
        }
    }

    private Rect2 GetHudRect()
    {
        Vector2 suggested = new(_telemetry.PlayBounds.Position.X + 18f, _telemetry.PlayBounds.Position.Y + 72f);
        return new Rect2(ClampPosition(_manualPosition ?? suggested), HudSize);
    }

    private Vector2 ClampPosition(Vector2 desired)
    {
        Rect2 bounds = _telemetry.PlayBounds;
        return new Vector2(
            Mathf.Clamp(desired.X, bounds.Position.X + 4f, Mathf.Max(bounds.Position.X + 4f, bounds.End.X - HudSize.X - 4f)),
            Mathf.Clamp(desired.Y, bounds.Position.Y + 4f, Mathf.Max(bounds.Position.Y + 4f, bounds.End.Y - HudSize.Y - 4f)));
    }
}
