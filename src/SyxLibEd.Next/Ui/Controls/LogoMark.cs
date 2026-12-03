using SyxLibEd.Next.Ui.Theme;

namespace SyxLibEd.Next.Ui.Controls;

/// <summary>
/// The SysexDB logo as it appears in the header of the website: a 4x4 grid of small squares.
/// The rows are the two bytes that open and close every SysEx message, in binary:
/// F0 = 1111 0000 and F7 = 1111 0111. The program icon has the same drawing
/// (tools\icon\generate_app_icon.py).
/// </summary>
public sealed class LogoMark : Control
{
    private const int SquareSize = 5;
    private const int SquareGap = 2;
    private const char LitBit = '1';
    private static readonly string[] LitRows = ["1111", "0000", "1111", "0111"];

    public LogoMark()
    {
        int sideLength = (LitRows.Length * SquareSize) + ((LitRows.Length - 1) * SquareGap);
        Size = new Size(sideLength, sideLength);
        Anchor = AnchorStyles.Left;
        Margin = new Padding(0, 0, ThemeSpacing.Medium, 0);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    protected override void OnPaint(PaintEventArgs paintEventArgs)
    {
        Graphics graphics = paintEventArgs.Graphics;
        graphics.Clear(Parent?.BackColor ?? ThemeColors.Background);
        using var litBrush = new SolidBrush(ThemeColors.Accent);
        using var unlitBrush = new SolidBrush(ThemeColors.Line);
        for (int rowIndex = 0; rowIndex < LitRows.Length; rowIndex++)
        {
            DrawRow(graphics, rowIndex, litBrush, unlitBrush);
        }
    }

    private static void DrawRow(Graphics graphics, int rowIndex, Brush litBrush, Brush unlitBrush)
    {
        string row = LitRows[rowIndex];
        int top = rowIndex * (SquareSize + SquareGap);
        for (int columnIndex = 0; columnIndex < row.Length; columnIndex++)
        {
            int left = columnIndex * (SquareSize + SquareGap);
            Brush brush = row[columnIndex] == LitBit ? litBrush : unlitBrush;
            graphics.FillRectangle(brush, left, top, SquareSize, SquareSize);
        }
    }
}
