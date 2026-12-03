using SyxLibEd.Next.Ui.Theme;

namespace SyxLibEd.Next.Ui.Controls;

/// <summary>
/// The black frame with a thin border that the website uses for text fields (CSS class
/// "input"). It holds a control that has no border of its own; the border turns orange when
/// the content has the focus, so you can see where you are typing.
/// </summary>
public sealed class DisplayFrame : Panel
{
    private const int SingleLinePadding = 6;

    public DisplayFrame(Control content, int contentPadding)
    {
        BackColor = ThemeColors.Display;
        Padding = new Padding(contentPadding + ThemeSpacing.BorderWidth);
        Margin = Padding.Empty;
        SetStyle(ControlStyles.ResizeRedraw, true);
        content.Dock = DockStyle.Fill;
        content.Enter += OnContentFocusChanged;
        content.Leave += OnContentFocusChanged;
        Controls.Add(content);
    }

    /// <summary>A frame just tall enough for a single-line text box.</summary>
    public static DisplayFrame CreateForSingleLine(TextBox textBox, int width)
    {
        int height = textBox.PreferredHeight + ((SingleLinePadding + ThemeSpacing.BorderWidth) * 2);
        return new DisplayFrame(textBox, SingleLinePadding)
        {
            Size = new Size(width, height),
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 0, ThemeSpacing.Small, 0),
        };
    }

    protected override void OnPaint(PaintEventArgs paintEventArgs)
    {
        base.OnPaint(paintEventArgs);
        Color borderColor = ContainsFocus ? ThemeColors.Accent : ThemeColors.Line;
        using var borderPen = new Pen(borderColor, ThemeSpacing.BorderWidth);
        paintEventArgs.Graphics.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
    }

    private void OnContentFocusChanged(object? sender, EventArgs eventArgs)
    {
        Invalidate();
    }
}
