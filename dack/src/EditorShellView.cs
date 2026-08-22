using Godot;
using System;

namespace Dack;

/// <summary>
/// Visual shell only. It owns editor chrome and mounting points, while the
/// DackSession and workspace controllers own all product state and commands.
/// </summary>
public partial class EditorShellView : PanelContainer
{
    public Label StatusLabel { get; }
    public VBoxContainer GlobalBarsHost { get; }
    public VBoxContainer ContextHost { get; }
    public TabContainer WorkspaceTabs { get; }
    public ScrollContainer InspectorHost { get; }
    public event Action? CloseRequested;

    public EditorShellView()
    {
        Name = "EditorShell";
        Position = new Vector2(24, 24);
        Size = new Vector2(1160, 520);
        MouseFilter = MouseFilterEnum.Stop;
        // Playset surfaces may cover the full playfield, but authoring chrome
        // remains above them and the quick strip. Focused modals (120) and the
        // launch/safety surfaces (200+) retain higher authority.
        ZIndex = 110;

        MarginContainer margin = new();
        margin.AddThemeConstantOverride("margin_left", 16);
        margin.AddThemeConstantOverride("margin_top", 14);
        margin.AddThemeConstantOverride("margin_right", 16);
        margin.AddThemeConstantOverride("margin_bottom", 14);
        AddChild(margin);

        VBoxContainer root = new();
        root.AddThemeConstantOverride("separation", 10);
        margin.AddChild(root);

        HBoxContainer top = new();
        root.AddChild(top);
        Label title = new()
        {
            Text = "DACK EDITOR  //  ONE SESSION  •  EIGHT WORKSPACES",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            ThemeTypeVariation = "DackChromeHeading"
        };
        top.AddChild(title);
        StatusLabel = new Label
        {
            Text = "P play  •  E edit  •  Esc hides editor  •  Ctrl+Alt+B Boss Key",
            VerticalAlignment = VerticalAlignment.Center
        };
        StatusLabel.AddThemeColorOverride("font_color", new Color("#AAB7C4"));
        StatusLabel.AddThemeFontSizeOverride("font_size", 12);
        top.AddChild(StatusLabel);
        Button close = new()
        {
            Text = "×",
            ThemeTypeVariation = "DackDangerButton",
            TooltipText = "Close Editor (Esc)",
            CustomMinimumSize = new Vector2(36, 34)
        };
        close.Pressed += () => CloseRequested?.Invoke();
        top.AddChild(close);

        GlobalBarsHost = new VBoxContainer();
        GlobalBarsHost.AddThemeConstantOverride("separation", 4);
        root.AddChild(GlobalBarsHost);
        ContextHost = new VBoxContainer();
        root.AddChild(ContextHost);

        HBoxContainer body = new()
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        body.AddThemeConstantOverride("separation", 12);
        root.AddChild(body);
        WorkspaceTabs = new TabContainer
        {
            Name = "StableWorkspaceTabs",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        body.AddChild(WorkspaceTabs);
        InspectorHost = new ScrollContainer
        {
            Name = "SelectionInspectorHost",
            CustomMinimumSize = new Vector2(300, 0),
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto
        };
        body.AddChild(InspectorHost);
    }

    public void ApplyShellTheme(Theme theme)
    {
        Theme = theme;
        AddThemeStyleboxOverride("panel", DackUiTheme.Surface(DackUiTheme.Chrome.ToHtml(), "#506271", 10, 1, 8));
    }
}
