namespace SyxLibEd.Next.Ui.Theme;

/// <summary>
/// The colors of the SysexDB design system: the same values as the CSS variables of the
/// website, so that the program and the site look alike.
/// </summary>
public static class ThemeColors
{
    public static readonly Color Background = ColorTranslator.FromHtml("#0c0d0f");
    public static readonly Color Panel = ColorTranslator.FromHtml("#141619");
    public static readonly Color Raised = ColorTranslator.FromHtml("#1b1e22");
    public static readonly Color Display = ColorTranslator.FromHtml("#000000");
    public static readonly Color Line = ColorTranslator.FromHtml("#2a2e34");
    public static readonly Color LineSoft = ColorTranslator.FromHtml("#1f2227");
    public static readonly Color Text = ColorTranslator.FromHtml("#ecebe6");
    public static readonly Color Muted = ColorTranslator.FromHtml("#8a9099");
    public static readonly Color Dim = ColorTranslator.FromHtml("#5b6169");
    public static readonly Color Accent = ColorTranslator.FromHtml("#ff5b1f");
    public static readonly Color AccentInk = ColorTranslator.FromHtml("#140700");
    public static readonly Color LedOk = ColorTranslator.FromHtml("#3ddc84");
    public static readonly Color LedWarn = ColorTranslator.FromHtml("#ffb020");
    public static readonly Color LedBad = ColorTranslator.FromHtml("#ff4d4d");

    /// <summary>
    /// Mixes two colors: with amount 0 the first one stays, with 1 it becomes the second.
    /// Used for the button states (disabled, pressed), which the website gets with opacity.
    /// </summary>
    public static Color Blend(Color color, Color other, double amount)
    {
        int red = BlendChannel(color.R, other.R, amount);
        int green = BlendChannel(color.G, other.G, amount);
        int blue = BlendChannel(color.B, other.B, amount);
        return Color.FromArgb(red, green, blue);
    }

    private static int BlendChannel(int value, int otherValue, double amount)
    {
        return (int)Math.Round(value + ((otherValue - value) * amount));
    }
}
