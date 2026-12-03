using SyxLibEd.Next.Ui.Theme;

namespace SyxLibEd.Next.Ui.Controls;

/// <summary>
/// The label of a field (the CSS class "label" of the website): small, uppercase,
/// monospaced and gray.
/// </summary>
public sealed class FieldLabel : Label
{
    public FieldLabel(string text)
    {
        Text = text.ToUpperInvariant();
        AutoSize = true;
        Font = ThemeFonts.Label;
        ForeColor = ThemeColors.Muted;
        Anchor = AnchorStyles.Left;
        Margin = new Padding(0, 0, ThemeSpacing.Small, 0);
        UseMnemonic = false;
    }
}
