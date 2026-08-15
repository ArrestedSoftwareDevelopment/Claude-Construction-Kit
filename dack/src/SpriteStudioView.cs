using Godot;
using System;

namespace Dack;

/// <summary>
/// Focused Assets-workspace surface. It owns Studio chrome, scrolling, close
/// lifecycle, and draft-status presentation while controls mount in ContentHost.
/// </summary>
public partial class SpriteStudioView : PanelContainer
{
    private readonly Label _draftStatus;
    private SpriteStudioSession? _session;

    public VBoxContainer ContentHost { get; }
    public string DraftStatusText => _draftStatus.Text;
    public event Action? CloseRequested;

    public SpriteStudioView()
    {
        Name = "SpriteStudioView";
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ExpandFill;

        MarginContainer margin = new();
        margin.AddThemeConstantOverride("margin_left", 18);
        margin.AddThemeConstantOverride("margin_top", 14);
        margin.AddThemeConstantOverride("margin_right", 18);
        margin.AddThemeConstantOverride("margin_bottom", 14);
        AddChild(margin);

        VBoxContainer root = new();
        root.AddThemeConstantOverride("separation", 10);
        margin.AddChild(root);

        HBoxContainer titleBar = new();
        titleBar.AddThemeConstantOverride("separation", 8);
        root.AddChild(titleBar);

        Label title = new()
        {
            Text = "SPRITE STUDIO  //  ASSETS WORKSPACE",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            ThemeTypeVariation = "DackHeading"
        };
        titleBar.AddChild(title);

        _draftStatus = new Label
        {
            Text = "DRAFT CLEAN",
            VerticalAlignment = VerticalAlignment.Center,
            ThemeTypeVariation = "DackMutedLabel"
        };
        titleBar.AddChild(_draftStatus);

        Button close = new()
        {
            Text = "×",
            ThemeTypeVariation = "DackDangerButton",
            TooltipText = "Close Sprite Studio (Esc)",
            CustomMinimumSize = new Vector2(42, 34)
        };
        close.Pressed += () => CloseRequested?.Invoke();
        titleBar.AddChild(close);

        ScrollContainer scroll = new()
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto
        };
        root.AddChild(scroll);

        ContentHost = new VBoxContainer
        {
            Name = "SpriteStudioContentHost",
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        };
        ContentHost.AddThemeConstantOverride("separation", 8);
        scroll.AddChild(ContentHost);
    }

    public void ApplyStudioTheme(Theme theme)
    {
        Theme = theme;
        AddThemeStyleboxOverride("panel", DackUiTheme.Surface("#F2EFE8", "#C8D0D6", 0, 1));
    }

    public void BindSession(SpriteStudioSession session)
    {
        if (_session is not null)
            _session.Changed -= OnSessionChanged;
        _session = session;
        _session.Changed += OnSessionChanged;
        RefreshDraftStatus();
    }

    public override void _ExitTree()
    {
        if (_session is not null)
            _session.Changed -= OnSessionChanged;
    }

    private void OnSessionChanged(SpriteStudioSessionChanged _) => RefreshDraftStatus();

    private void RefreshDraftStatus()
    {
        if (_session is null || !_session.IsDirty)
        {
            _draftStatus.Text = "DRAFT CLEAN";
            _draftStatus.Modulate = new Color("#52606D");
            return;
        }

        _draftStatus.Text = $"UNSAVED  •  {_session.DirtyReason}";
        _draftStatus.Modulate = new Color("#C2415D");
    }
}

