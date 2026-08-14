using Godot;

namespace Dack;

/// <summary>
/// Shared editor visual language. The source document remains the visual hero;
/// DACK chrome stays compact, neutral, legible, and consistent across owned
/// workspaces. Only the small curated Kenney manifest below ships at runtime.
/// </summary>
public static class DackUiTheme
{
    public static readonly Color Ink = new("#202A34");
    public static readonly Color MutedInk = new("#5D6975");
    public static readonly Color Chrome = new("#202A34");
    public static readonly Color ChromeRaised = new("#2B3946");
    public static readonly Color Paper = new("#F7F5EF");
    public static readonly Color Card = new("#FFFDF8");
    public static readonly Color Teal = new("#5CB8A7");
    public static readonly Color Magenta = new("#E92ACB");
    public static readonly Color Amber = new("#F4C95D");
    public static readonly Color Danger = new("#E84C5B");

    private const string AssetRoot = "res://assets/third_party/kenney-ui/";

    public static Theme Create()
    {
        Theme theme = new();

        StyleBoxTexture normal = NinePatch("button_rectangle_depth_flat.png", 12, 10, 12, 14);
        StyleBoxTexture hover = NinePatch("button_rectangle_depth_flat.png", 12, 10, 12, 14);
        hover.ModulateColor = new Color("#F3F7FA");
        StyleBoxTexture pressed = NinePatch("button_rectangle_flat.png", 12, 10, 12, 10);
        pressed.ModulateColor = new Color("#E7EEF2");
        StyleBoxFlat disabled = Surface("#D9DEE2", "#B9C1C8", 5, 1);
        StyleBoxFlat focus = Surface("#00000000", Teal.ToHtml(), 5, 2);

        theme.SetStylebox("normal", "Button", normal);
        theme.SetStylebox("hover", "Button", hover);
        theme.SetStylebox("pressed", "Button", pressed);
        theme.SetStylebox("disabled", "Button", disabled);
        theme.SetStylebox("focus", "Button", focus);
        theme.SetColor("font_color", "Button", Ink);
        theme.SetColor("font_hover_color", "Button", Ink);
        theme.SetColor("font_pressed_color", "Button", Ink);
        theme.SetColor("font_focus_color", "Button", Ink);
        theme.SetColor("font_disabled_color", "Button", new Color("#77838D"));
        theme.SetFontSize("font_size", "Button", 12);

        theme.SetTypeVariation("DackPrimaryButton", "Button");
        theme.SetStylebox("normal", "DackPrimaryButton", Surface(Magenta.ToHtml(), "#FF75EA", 6, 2, 5));
        theme.SetStylebox("hover", "DackPrimaryButton", Surface("#F044D6", "#FF9AF0", 6, 2, 5));
        theme.SetStylebox("pressed", "DackPrimaryButton", Surface("#C820AE", "#FF75EA", 6, 2));
        theme.SetColor("font_color", "DackPrimaryButton", Colors.White);
        theme.SetColor("font_hover_color", "DackPrimaryButton", Colors.White);
        theme.SetColor("font_pressed_color", "DackPrimaryButton", Colors.White);

        theme.SetTypeVariation("DackDangerButton", "Button");
        theme.SetStylebox("normal", "DackDangerButton", Surface(Danger.ToHtml(), "#FF8590", 6, 2, 4));
        theme.SetStylebox("hover", "DackDangerButton", Surface("#F45A68", "#FFADB4", 6, 2, 4));
        theme.SetStylebox("pressed", "DackDangerButton", Surface("#C93B48", "#FF8590", 6, 2));
        theme.SetColor("font_color", "DackDangerButton", Colors.White);
        theme.SetColor("font_hover_color", "DackDangerButton", Colors.White);
        theme.SetColor("font_pressed_color", "DackDangerButton", Colors.White);

        theme.SetTypeVariation("DackSectionButton", "Button");
        theme.SetStylebox("normal", "DackSectionButton", Surface(ChromeRaised.ToHtml(), "#45596B", 5, 1));
        theme.SetStylebox("hover", "DackSectionButton", Surface("#3B5062", Teal.ToHtml(), 5, 1));
        theme.SetStylebox("pressed", "DackSectionButton", Surface("#18232C", Teal.ToHtml(), 5, 1));
        theme.SetColor("font_color", "DackSectionButton", Paper);
        theme.SetColor("font_hover_color", "DackSectionButton", Colors.White);
        theme.SetColor("font_pressed_color", "DackSectionButton", Colors.White);

        theme.SetStylebox("panel", "PanelContainer", Surface(Paper.ToHtml(), "#CAD1D6", 7, 1));
        theme.SetStylebox("panel", "PopupPanel", Surface(Card.ToHtml(), "#AEB8C0", 7, 1, 6));
        theme.SetStylebox("panel", "TooltipPanel", Surface(Chrome.ToHtml(), "#5B6D7B", 5, 1, 5));
        theme.SetColor("font_color", "TooltipLabel", Paper);

        theme.SetStylebox("normal", "LineEdit", Surface(Colors.White.ToHtml(), "#B7C0C8", 5, 1));
        theme.SetStylebox("focus", "LineEdit", Surface(Colors.White.ToHtml(), Teal.ToHtml(), 5, 2));
        theme.SetColor("font_color", "LineEdit", Ink);
        theme.SetColor("font_placeholder_color", "LineEdit", new Color("#84909A"));

        theme.SetStylebox("normal", "OptionButton", normal);
        theme.SetStylebox("hover", "OptionButton", hover);
        theme.SetStylebox("pressed", "OptionButton", pressed);
        theme.SetStylebox("focus", "OptionButton", focus);
        theme.SetColor("font_color", "OptionButton", Ink);
        theme.SetColor("font_hover_color", "OptionButton", Ink);
        theme.SetColor("font_pressed_color", "OptionButton", Ink);
        theme.SetIcon("arrow", "OptionButton", LoadTexture("arrow_basic_s_small.png"));

        theme.SetIcon("unchecked", "CheckBox", LoadTexture("check_square_grey_square.png"));
        theme.SetIcon("checked", "CheckBox", LoadTexture("check_square_color_checkmark.png"));
        theme.SetColor("font_color", "CheckBox", Ink);
        theme.SetColor("font_hover_color", "CheckBox", Ink);
        theme.SetColor("font_pressed_color", "CheckBox", Ink);

        theme.SetStylebox("tab_unselected", "TabContainer", Surface("#DCE2E6", "#BAC4CB", 5, 1));
        theme.SetStylebox("tab_hovered", "TabContainer", Surface("#EDF1F3", Teal.ToHtml(), 5, 1));
        theme.SetStylebox("tab_selected", "TabContainer", Surface(Paper.ToHtml(), Teal.ToHtml(), 5, 2));
        theme.SetStylebox("panel", "TabContainer", Surface(Paper.ToHtml(), "#BAC4CB", 6, 1));
        theme.SetColor("font_unselected_color", "TabContainer", MutedInk);
        theme.SetColor("font_hovered_color", "TabContainer", Ink);
        theme.SetColor("font_selected_color", "TabContainer", Ink);

        theme.SetTypeVariation("DackHeading", "Label");
        string headingFontPath = AssetRoot + "Kenney Future Narrow.ttf";
        FontFile? headingFont = ResourceLoader.Exists(headingFontPath)
            ? GD.Load<FontFile>(headingFontPath)
            : null;
        if (headingFont is not null)
            theme.SetFont("font", "DackHeading", headingFont);
        theme.SetColor("font_color", "DackHeading", Ink);
        theme.SetFontSize("font_size", "DackHeading", 16);

        theme.SetTypeVariation("DackChromeHeading", "Label");
        if (headingFont is not null)
            theme.SetFont("font", "DackChromeHeading", headingFont);
        theme.SetColor("font_color", "DackChromeHeading", Paper);
        theme.SetFontSize("font_size", "DackChromeHeading", 18);

        theme.SetTypeVariation("DackMutedLabel", "Label");
        theme.SetColor("font_color", "DackMutedLabel", MutedInk);
        theme.SetFontSize("font_size", "DackMutedLabel", 12);

        return theme;
    }

    public static StyleBoxFlat Surface(string fill, string border = "#00000000", int radius = 6, int borderWidth = 0, int shadowSize = 0)
    {
        StyleBoxFlat style = new()
        {
            BgColor = new Color(fill),
            BorderColor = new Color(border),
            ShadowColor = new Color(0, 0, 0, shadowSize > 0 ? 0.18f : 0f),
            ShadowSize = shadowSize,
            ShadowOffset = shadowSize > 0 ? new Vector2(1, 2) : Vector2.Zero
        };
        style.SetCornerRadiusAll(radius);
        style.SetBorderWidthAll(borderWidth);
        style.ContentMarginLeft = 10;
        style.ContentMarginRight = 10;
        style.ContentMarginTop = 6;
        style.ContentMarginBottom = 6;
        return style;
    }

    private static StyleBoxTexture NinePatch(string fileName, float left, float top, float right, float bottom)
    {
        StyleBoxTexture style = new() { Texture = LoadTexture(fileName) };
        style.SetTextureMargin(Side.Left, left);
        style.SetTextureMargin(Side.Top, top);
        style.SetTextureMargin(Side.Right, right);
        style.SetTextureMargin(Side.Bottom, bottom);
        style.ContentMarginLeft = 14;
        style.ContentMarginRight = 14;
        style.ContentMarginTop = 8;
        style.ContentMarginBottom = 10;
        return style;
    }

    private static Texture2D LoadTexture(string fileName)
    {
        string resourcePath = AssetRoot + fileName;
        if (ResourceLoader.Exists(resourcePath))
        {
            Texture2D? imported = GD.Load<Texture2D>(resourcePath);
            if (imported is not null)
                return imported;
        }

        Image image = Image.LoadFromFile(ProjectSettings.GlobalizePath(resourcePath));
        if (!image.IsEmpty())
            return ImageTexture.CreateFromImage(image);

        Image fallback = Image.CreateEmpty(2, 2, false, Image.Format.Rgba8);
        fallback.Fill(Colors.White);
        return ImageTexture.CreateFromImage(fallback);
    }
}
