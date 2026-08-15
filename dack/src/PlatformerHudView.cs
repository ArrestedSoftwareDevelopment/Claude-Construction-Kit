using Godot;

namespace Dack;

public readonly record struct PlatformerHudTelemetry(
    int Score,
    int Lives,
    int Health,
    int MaxHealth,
    int Deaths,
    int VisibleEnemies,
    int EnemyShots,
    float EnemyRange,
    string Status,
    bool Visible);

/// <summary>
/// Platformer runtime telemetry projection. It owns presentation, movement,
/// and clamping only; gameplay counters remain authoritative in the runtime.
/// </summary>
public partial class PlatformerHudView : PanelContainer, IPlaysetHud<PlatformerHudTelemetry>
{
    private readonly Label _telemetryLabel;
    private bool _dragging;
    private PlatformerHudTelemetry _lastTelemetry;
    private bool _hasTelemetry;

    public string TelemetryText => _telemetryLabel.Text;

    public bool HudEditable
    {
        get => MouseFilter == MouseFilterEnum.Stop;
        set
        {
            MouseFilter = value ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
            MouseDefaultCursorShape = value ? CursorShape.Move : CursorShape.Arrow;
            if (!value)
                _dragging = false;
        }
    }

    public PlatformerHudView()
    {
        Name = "PlatformerHud";
        Position = new Vector2(18, 78);
        MouseFilter = MouseFilterEnum.Stop;
        AddThemeStyleboxOverride("panel", DackUiTheme.Surface("#202A34", "#202A34", 8, 0));
        GuiInput += OnHudInput;

        MarginContainer margin = new();
        margin.AddThemeConstantOverride("margin_left", 10);
        margin.AddThemeConstantOverride("margin_top", 8);
        margin.AddThemeConstantOverride("margin_right", 10);
        margin.AddThemeConstantOverride("margin_bottom", 8);
        AddChild(margin);

        _telemetryLabel = new Label
        {
            CustomMinimumSize = new Vector2(210, 46)
        };
        _telemetryLabel.AddThemeColorOverride("font_color", new Color("#F7F5EF"));
        _telemetryLabel.AddThemeFontSizeOverride("font_size", 13);
        margin.AddChild(_telemetryLabel);
    }

    public void ApplyTelemetry(PlatformerHudTelemetry telemetry)
    {
        Visible = telemetry.Visible;
        if (_hasTelemetry && telemetry == _lastTelemetry)
            return;

        _hasTelemetry = true;
        _lastTelemetry = telemetry;
        _telemetryLabel.Text =
            $"SCORE  {telemetry.Score}\n"
            + $"LIVES  {telemetry.Lives}   HP {telemetry.Health}/{telemetry.MaxHealth}   DEATHS {telemetry.Deaths}\n"
            + $"ENEMY  {telemetry.VisibleEnemies}   SHOTS {telemetry.EnemyShots}   RNG {telemetry.EnemyRange:0}\n"
            + telemetry.Status;
    }

    public void ResetPosition()
    {
        Position = new Vector2(18, 78);
    }

    private void OnHudInput(InputEvent inputEvent)
    {
        if (!HudEditable)
            return;

        if (inputEvent is InputEventMouseButton button && button.ButtonIndex == MouseButton.Left)
        {
            _dragging = button.Pressed;
            AcceptEvent();
        }
        else if (inputEvent is InputEventMouseMotion motion && _dragging)
        {
            Position = ClampToParent(Position + motion.Relative);
            AcceptEvent();
        }
    }

    private Vector2 ClampToParent(Vector2 desired)
    {
        Vector2 bounds = GetParent() is Control parent ? parent.Size : GetViewportRect().Size;
        Vector2 maximum = new(
            Mathf.Max(0, bounds.X - Size.X),
            Mathf.Max(0, bounds.Y - Size.Y));
        return new Vector2(
            Mathf.Clamp(desired.X, 0, maximum.X),
            Mathf.Clamp(desired.Y, 0, maximum.Y));
    }
}
