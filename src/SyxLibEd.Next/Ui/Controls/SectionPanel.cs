using System.Drawing.Drawing2D;
using SyxLibEd.Next.Ui.Theme;

namespace SyxLibEd.Next.Ui.Controls;

/// <summary>
/// A panel of the window (the CSS class "panel" of the website): dark gray background, thin
/// rounded border, uppercase title at the top left and, on the right, a short note (for
/// example the number of bytes). The controls added to it end up below the title.
/// </summary>
public sealed class SectionPanel : Panel
{
    private const int TitleAreaHeight = 34;
    private const TextFormatFlags TitleFlags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
    private const TextFormatFlags CaptionFlags = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;

    private readonly string title;
    private string caption = string.Empty;

    public SectionPanel(string title)
    {
        this.title = title.ToUpperInvariant();
        BackColor = ThemeColors.Panel;
        ForeColor = ThemeColors.Text;
        Padding = new Padding(ThemeSpacing.Medium, TitleAreaHeight, ThemeSpacing.Medium, ThemeSpacing.Medium);
        SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
    }

    /// <summary>The note to the right of the title.</summary>
    public void SetCaption(string newCaption)
    {
        caption = newCaption.ToUpperInvariant();
        Invalidate(GetTitleBounds());
    }

    /// <summary>The corners outside the rounded border take the color of what is behind the panel.</summary>
    protected override void OnPaintBackground(PaintEventArgs paintEventArgs)
    {
        Graphics graphics = paintEventArgs.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Parent?.BackColor ?? ThemeColors.Background);
        var panelBounds = new Rectangle(0, 0, Width - 1, Height - 1);
        using GraphicsPath panelPath = RoundedShapes.CreateRectanglePath(panelBounds, ThemeSpacing.CornerRadius);
        using var fillBrush = new SolidBrush(BackColor);
        using var borderPen = new Pen(ThemeColors.LineSoft, ThemeSpacing.BorderWidth);
        graphics.FillPath(fillBrush, panelPath);
        graphics.DrawPath(borderPen, panelPath);
    }

    protected override void OnPaint(PaintEventArgs paintEventArgs)
    {
        base.OnPaint(paintEventArgs);
        Rectangle titleBounds = GetTitleBounds();
        TextRenderer.DrawText(paintEventArgs.Graphics, title, ThemeFonts.Label, titleBounds, ThemeColors.Muted, TitleFlags);
        TextRenderer.DrawText(paintEventArgs.Graphics, caption, ThemeFonts.Label, titleBounds, ThemeColors.Dim, CaptionFlags);
    }

    private Rectangle GetTitleBounds()
    {
        return new Rectangle(ThemeSpacing.Medium, 0, Width - (ThemeSpacing.Medium * 2), TitleAreaHeight);
    }
}
