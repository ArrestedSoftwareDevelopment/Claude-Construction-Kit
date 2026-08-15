using Godot;
using System;

namespace Dack;

/// <summary>Modeless selection-Inspector presentation. Selection and property
/// ownership remain in DackSession and the Inspector controller.</summary>
public partial class InspectorModalView : PanelContainer
{
    private bool _dragging;
    private Vector2 _dragOffset;
    public Label TitleLabel { get; }
    public VBoxContainer ContentHost { get; }
    public event Action? CloseRequested;

    public InspectorModalView()
    {
        Name = "InspectorModal";
        Visible = false;
        Position = new Vector2(24, 24);
        Size = new Vector2(390, 680);
        CustomMinimumSize = new Vector2(330, 360);
        MouseFilter = MouseFilterEnum.Stop;
        ZIndex = 120;

        VBoxContainer root = new();
        root.AddThemeConstantOverride("separation", 0);
        AddChild(root);
        PanelContainer titleBar = new()
        {
            CustomMinimumSize = new Vector2(0, 46),
            MouseFilter = MouseFilterEnum.Stop,
            MouseDefaultCursorShape = CursorShape.Move
        };
        titleBar.GuiInput += OnTitleInput;
        root.AddChild(titleBar);
        MarginContainer margin = new();
        margin.AddThemeConstantOverride("margin_left", 12);
        margin.AddThemeConstantOverride("margin_top", 6);
        margin.AddThemeConstantOverride("margin_right", 6);
        margin.AddThemeConstantOverride("margin_bottom", 6);
        titleBar.AddChild(margin);
        HBoxContainer row = new();
        margin.AddChild(row);
        TitleLabel = new Label
        {
            Text = "SELECTION INSPECTOR",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            VerticalAlignment = VerticalAlignment.Center,
            ThemeTypeVariation = "DackChromeHeading"
        };
        TitleLabel.AddThemeFontSizeOverride("font_size", 14);
        row.AddChild(TitleLabel);
        Button close = new()
        {
            Text = "×",
            ThemeTypeVariation = "DackDangerButton",
            TooltipText = "Close Inspector (Esc)",
            CustomMinimumSize = new Vector2(38, 32)
        };
        close.Pressed += () => CloseRequested?.Invoke();
        row.AddChild(close);
        ContentHost = new VBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        root.AddChild(ContentHost);
    }

    public void ApplyInspectorTheme(Theme theme)
    {
        Theme = theme;
        AddThemeStyleboxOverride("panel", DackUiTheme.Surface(DackUiTheme.Paper.ToHtml(), "#AEB8C0", 10, 1, 7));
    }

    public void OpenAt(string title, Vector2 requestedPosition, Vector2 viewportSize)
    {
        TitleLabel.Text = title.ToUpperInvariant();
        Size = new Vector2(Mathf.Min(390f, Mathf.Max(330f, viewportSize.X - 24f)), Mathf.Min(720f, Mathf.Max(360f, viewportSize.Y - 24f)));
        Position = ClampPosition(requestedPosition + new Vector2(14f, 10f), viewportSize);
        Visible = true;
        MoveToFront();
    }

    private void OnTitleInput(InputEvent inputEvent)
    {
        if (inputEvent is InputEventMouseButton button && button.ButtonIndex == MouseButton.Left)
        {
            _dragging = button.Pressed;
            if (button.Pressed)
                _dragOffset = GetViewport().GetMousePosition() - Position;
            AcceptEvent();
        }
        else if (inputEvent is InputEventMouseMotion && _dragging)
        {
            Position = ClampPosition(GetViewport().GetMousePosition() - _dragOffset, GetViewportRect().Size);
            AcceptEvent();
        }
    }

    private Vector2 ClampPosition(Vector2 desired, Vector2 viewportSize)
    {
        const float edge = 8f;
        return new Vector2(
            Mathf.Clamp(desired.X, edge, Mathf.Max(edge, viewportSize.X - Size.X - edge)),
            Mathf.Clamp(desired.Y, edge, Mathf.Max(edge, viewportSize.Y - Size.Y - edge)));
    }
}
