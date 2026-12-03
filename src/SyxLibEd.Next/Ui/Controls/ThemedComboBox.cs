using System.Drawing.Drawing2D;
using SyxLibEd.Next.Ui.Theme;

namespace SyxLibEd.Next.Ui.Controls;

/// <summary>
/// A drop-down list with the SysexDB colors. The items of the open list are painted by
/// OnDrawItem. The closed box is repainted completely after Windows, which would otherwise
/// draw a black arrow on a black background and, when the box is disabled, a white border.
/// </summary>
public sealed class ThemedComboBox : ComboBox
{
    private const int PaintMessage = 0x000F;
    private const int ItemRowHeight = 22;
    private const int ArrowAreaWidth = 22;
    private const int ArrowHalfWidth = 4;
    private const int ArrowHeight = 4;
    private const float ArrowLineWidth = 1.5f;
    private const TextFormatFlags ItemFlags =
        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;

    public ThemedComboBox(int width)
    {
        Width = width;
        DropDownStyle = ComboBoxStyle.DropDownList;
        DrawMode = DrawMode.OwnerDrawFixed;
        FlatStyle = FlatStyle.Flat;
        ItemHeight = ItemRowHeight;
        BackColor = ThemeColors.Display;
        ForeColor = ThemeColors.Text;
        Font = ThemeFonts.Body;
        Anchor = AnchorStyles.Left;
        Margin = new Padding(0, 0, ThemeSpacing.Large, 0);
    }

    protected override void OnDrawItem(DrawItemEventArgs drawItemEventArgs)
    {
        bool isClosedBox = drawItemEventArgs.State.HasFlag(DrawItemState.ComboBoxEdit);
        bool isHighlighted = drawItemEventArgs.State.HasFlag(DrawItemState.Selected) && !isClosedBox;
        using var backgroundBrush = new SolidBrush(isHighlighted ? ThemeColors.Raised : ThemeColors.Display);
        drawItemEventArgs.Graphics.FillRectangle(backgroundBrush, drawItemEventArgs.Bounds);
        if (drawItemEventArgs.Index < 0)
        {
            return;
        }

        string itemText = GetItemText(Items[drawItemEventArgs.Index]) ?? string.Empty;
        Color textColor = Enabled ? ThemeColors.Text : ThemeColors.Dim;
        Rectangle textBounds = Rectangle.Inflate(drawItemEventArgs.Bounds, -ThemeSpacing.ExtraSmall, 0);
        TextRenderer.DrawText(drawItemEventArgs.Graphics, itemText, Font, textBounds, textColor, ItemFlags);
    }

    protected override void WndProc(ref Message message)
    {
        base.WndProc(ref message);
        if (message.Msg == PaintMessage)
        {
            DrawClosedBox();
        }
    }

    private void DrawClosedBox()
    {
        using Graphics graphics = CreateGraphics();
        using var backgroundBrush = new SolidBrush(ThemeColors.Display);
        using var borderPen = new Pen(Focused ? ThemeColors.Accent : ThemeColors.Line, ThemeSpacing.BorderWidth);
        graphics.FillRectangle(backgroundBrush, ClientRectangle);
        graphics.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
        var arrowArea = new Rectangle(Width - ArrowAreaWidth, 0, ArrowAreaWidth, Height);
        var textBounds = new Rectangle(ThemeSpacing.Small, 0, Width - ArrowAreaWidth - ThemeSpacing.Small, Height);
        string selectedText = GetItemText(SelectedItem) ?? string.Empty;
        TextRenderer.DrawText(graphics, selectedText, Font, textBounds, Enabled ? ThemeColors.Text : ThemeColors.Dim, ItemFlags);
        DrawArrow(graphics, arrowArea);
    }

    private void DrawArrow(Graphics graphics, Rectangle arrowArea)
    {
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        int centerX = arrowArea.Left + (arrowArea.Width / 2);
        int topY = arrowArea.Top + ((arrowArea.Height - ArrowHeight) / 2);
        Point[] arrowPoints =
        [
            new Point(centerX - ArrowHalfWidth, topY),
            new Point(centerX, topY + ArrowHeight),
            new Point(centerX + ArrowHalfWidth, topY),
        ];
        using var arrowPen = new Pen(Enabled ? ThemeColors.Muted : ThemeColors.Dim, ArrowLineWidth);
        graphics.DrawLines(arrowPen, arrowPoints);
    }
}
