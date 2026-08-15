using Godot;
using System;

namespace Dack;

public readonly record struct BrickbatHudTelemetry(
    int Score,
    int Hits,
    int RemainingTargets,
    int ReserveBalls,
    int LiveBalls,
    int MultiballCooldownSeconds,
    TextObjectGranularity Granularity,
    TextCollisionMode CollisionMode,
    string OcrStatus,
    string FoundWords,
    Rect2 PlayBounds,
    Vector2 SuggestedPosition,
    bool Visible);

/// <summary>
/// Brickbat telemetry projection. Ball/target simulation publishes values;
/// this scene owns score-panel drawing, poem layout, edit chrome, and position.
/// </summary>
public partial class BrickbatHudView : Control, IPlaysetHud<BrickbatHudTelemetry>
{
    private static readonly Vector2 HudSize = new(224, 218);
    private BrickbatHudTelemetry _telemetry;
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

    public string TelemetrySummary => $"SCORE {_telemetry.Score} LEFT {_telemetry.RemainingTargets}";

    public BrickbatHudView()
    {
        Name = "BrickbatHud";
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public void ApplyTelemetry(BrickbatHudTelemetry telemetry)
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
        DrawRect(hud, new Color("#202A34", 0.88f), true);
        DrawRect(hud, new Color("#D9E3EA", 0.65f), false, 1f);
        if (HudEditable)
        {
            DrawRect(hud.Grow(3f), new Color("#FF2BD6", 0.44f), false, 2f);
            DrawCircle(hud.Position + new Vector2(hud.Size.X - 12f, 12f), 4f, new Color("#FFF0A8"));
        }

        DrawString(ThemeDB.FallbackFont, hud.Position + new Vector2(12, 22), $"SCORE  {_telemetry.Score}", HorizontalAlignment.Left, hud.Size.X - 24, 15, new Color("#F7F5EF"));
        DrawString(ThemeDB.FallbackFont, hud.Position + new Vector2(12, 42), $"HITS   {_telemetry.Hits}", HorizontalAlignment.Left, hud.Size.X - 24, 13, new Color("#D9E3EA"));
        DrawString(ThemeDB.FallbackFont, hud.Position + new Vector2(12, 60), $"LEFT   {_telemetry.RemainingTargets}", HorizontalAlignment.Left, hud.Size.X - 24, 13, new Color("#D9E3EA"));
        DrawString(ThemeDB.FallbackFont, hud.Position + new Vector2(12, 78), $"BALLS  {_telemetry.ReserveBalls} stock / {_telemetry.LiveBalls} live", HorizontalAlignment.Left, hud.Size.X - 24, 13, new Color("#D9E3EA"));
        DrawString(ThemeDB.FallbackFont, hud.Position + new Vector2(12, 96), $"MB CD  {_telemetry.MultiballCooldownSeconds,2}s", HorizontalAlignment.Left, hud.Size.X - 24, 12, new Color("#D9E3EA"));
        DrawString(ThemeDB.FallbackFont, hud.Position + new Vector2(12, 114), $"{_telemetry.Granularity.ToString().ToUpperInvariant(),-6} {_telemetry.CollisionMode.ToString().ToUpperInvariant()}", HorizontalAlignment.Left, hud.Size.X - 24, 12, new Color("#D9E3EA"));
        DrawString(ThemeDB.FallbackFont, hud.Position + new Vector2(12, 132), _telemetry.OcrStatus, HorizontalAlignment.Left, hud.Size.X - 24, 12, new Color("#8A97A5"));
        DrawFoundPoem(hud);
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

    private void DrawFoundPoem(Rect2 hud)
    {
        string[] words = string.IsNullOrEmpty(_telemetry.FoundWords)
            ? []
            : _telemetry.FoundWords.Split('\u001f', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            DrawString(ThemeDB.FallbackFont, hud.Position + new Vector2(12, 154), "FOUND POEM  0/7", HorizontalAlignment.Center, hud.Size.X - 24, 11, new Color("#8A97A5"));
            return;
        }

        if (words.Length < 7)
        {
            DrawString(ThemeDB.FallbackFont, hud.Position + new Vector2(12, 154), $"FOUND POEM  {words.Length}/7", HorizontalAlignment.Center, hud.Size.X - 24, 11, new Color("#FF2BD6"));
            DrawString(ThemeDB.FallbackFont, hud.Position + new Vector2(12, 174), string.Join("  ", words), HorizontalAlignment.Center, hud.Size.X - 24, 11, new Color("#FFF0A8"));
            return;
        }

        DrawString(ThemeDB.FallbackFont, hud.Position + new Vector2(12, 154), $"FOUND POEM  {words.Length} WORDS", HorizontalAlignment.Center, hud.Size.X - 24, 11, new Color("#FF2BD6"));
        string[] lines = BuildFoundPoemLines(words);
        for (int i = 0; i < lines.Length; i++)
            DrawString(ThemeDB.FallbackFont, hud.Position + new Vector2(12, 174 + i * 17), lines[i], HorizontalAlignment.Center, hud.Size.X - 24, 11, new Color("#FFF0A8"));
    }

    private static string[] BuildFoundPoemLines(string[] words)
    {
        int[] lineLengths = words.Length switch
        {
            7 => [2, 3, 2],
            8 => [3, 2, 3],
            9 => [3, 3, 3],
            _ => [3, 4, 3]
        };
        string[] lines = new string[3];
        int wordIndex = 0;
        for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++)
        {
            int count = Math.Min(lineLengths[lineIndex], words.Length - wordIndex);
            lines[lineIndex] = string.Join("  ", words, wordIndex, count);
            wordIndex += count;
        }
        return lines;
    }

    private Rect2 GetHudRect()
    {
        Vector2 position = _manualPosition is Vector2 manual
            ? ClampPosition(manual)
            : ClampPosition(_telemetry.SuggestedPosition);
        return new Rect2(position, HudSize);
    }

    private Vector2 ClampPosition(Vector2 desired)
    {
        Rect2 bounds = _telemetry.PlayBounds;
        return new Vector2(
            Mathf.Clamp(desired.X, bounds.Position.X + 4f, Mathf.Max(bounds.Position.X + 4f, bounds.End.X - HudSize.X - 4f)),
            Mathf.Clamp(desired.Y, bounds.Position.Y + 4f, Mathf.Max(bounds.Position.Y + 4f, bounds.End.Y - HudSize.Y - 4f)));
    }
}
