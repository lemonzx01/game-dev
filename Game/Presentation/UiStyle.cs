using Godot;

namespace Game.Presentation;

// Shared look for on-screen panels: a dark translucent box with padding, so text never sits directly on the map.
public static class UiStyle
{
    public static void Panel(Label label, int fontSize = 15)
    {
        var box = new StyleBoxFlat
        {
            BgColor = new Color(0.06f, 0.08f, 0.11f, 0.78f),
            ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 6, ContentMarginBottom = 6,
            CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4, CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4,
        };
        label.MouseFilter = Control.MouseFilterEnum.Stop; // clicks stay on the panel; the wheel still zooms
        label.AddThemeStyleboxOverride("normal", box);
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", new Color(0.93f, 0.93f, 0.88f));
    }

    /// <summary>A button in the panels' look. It never takes the keyboard, so Space, Tab and the arrows stay with the game.</summary>
    public static Button Button(string text)
    {
        var button = new Button { Text = text, FocusMode = Control.FocusModeEnum.None };
        button.AddThemeFontSizeOverride("font_size", 13);
        foreach (var (state, color) in new[] { ("normal", new Color(0.06f, 0.08f, 0.11f, 0.82f)), ("hover", new Color(0.17f, 0.21f, 0.27f, 0.92f)),
            ("pressed", new Color(0.55f, 0.40f, 0.14f, 0.95f)), ("hover_pressed", new Color(0.62f, 0.46f, 0.18f, 0.95f)) })
            button.AddThemeStyleboxOverride(state, new StyleBoxFlat
            {
                BgColor = color, ContentMarginLeft = 9, ContentMarginRight = 9, ContentMarginTop = 5, ContentMarginBottom = 5,
                CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4, CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4,
            });
        return button;
    }
}
