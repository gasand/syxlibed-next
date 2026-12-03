using System.Runtime.InteropServices;
using SyxLibEd.Next.Ui.Theme;

namespace SyxLibEd.Next.Ui.Controls;

/// <summary>
/// A list with columns in the SysexDB colors. Headers and rows are painted here because the
/// standard Windows list stays white. One chosen column takes the space left over: without
/// it, a light strip painted by Windows would remain to the right of the last header.
/// </summary>
public sealed class ThemedListView : ListView
{
    private const int PaintMessage = 0x000F;
    private const int RowHeight = 26;
    private const int CellPadding = 8;
    private const int SelectionBarWidth = 3;
    private const int MinimumFillColumnWidth = 120;
    private const int NoFillColumn = -1;
    private const int CalculateClientAreaMessage = 0x0083;
    private const int WindowStyleIndex = -16;
    private const int HorizontalScrollBarStyle = 0x00100000;
    private const TextFormatFlags CellFlags =
        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
    private const TextFormatFlags EmptyTextFlags =
        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;

    private readonly string emptyText;

    /// <summary>
    /// ListView has no row height: it takes the height of the small icons.
    /// This empty image list is only there to give the rows the height we want.
    /// </summary>
    private readonly ImageList rowHeightImageList = new() { ImageSize = new Size(1, RowHeight) };

    private int fillColumnIndex = NoFillColumn;
    private bool isFillColumnResizePending;

    /// <param name="emptyText">The text shown in the middle as long as the list is empty.</param>
    public ThemedListView(string emptyText)
    {
        this.emptyText = emptyText;
        View = View.Details;
        FullRowSelect = true;
        MultiSelect = false;
        HideSelection = false;
        OwnerDraw = true;
        DoubleBuffered = true;
        BorderStyle = BorderStyle.None;
        HeaderStyle = ColumnHeaderStyle.Nonclickable;
        BackColor = ThemeColors.Display;
        ForeColor = ThemeColors.Text;
        Font = ThemeFonts.Body;
        SmallImageList = rowHeightImageList;
    }

    /// <summary>Chooses the column that widens to fill the free space.</summary>
    public void FillRemainingWidthWithColumn(int columnIndex)
    {
        fillColumnIndex = columnIndex;
        ResizeFillColumn();
    }

    /// <summary>Replaces all the rows in one go, without repainting the list at every row.</summary>
    public void ReplaceItems(IEnumerable<ListViewItem> items)
    {
        BeginUpdate();
        Items.Clear();
        Items.AddRange(items.ToArray());
        EndUpdate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            rowHeightImageList.Dispose();
        }

        base.Dispose(disposing);
    }

    protected override void OnHandleCreated(EventArgs eventArgs)
    {
        base.OnHandleCreated(eventArgs);
        WindowTheming.UseDarkScrollBars(Handle);
        ResizeFillColumn();
    }

    protected override void OnClientSizeChanged(EventArgs eventArgs)
    {
        base.OnClientSizeChanged(eventArgs);
        ResizeFillColumn();
    }

    protected override void OnDrawColumnHeader(DrawListViewColumnHeaderEventArgs headerEventArgs)
    {
        Graphics graphics = headerEventArgs.Graphics;
        Rectangle bounds = headerEventArgs.Bounds;
        using var backgroundBrush = new SolidBrush(ThemeColors.Raised);
        using var linePen = new Pen(ThemeColors.Line, ThemeSpacing.BorderWidth);
        graphics.FillRectangle(backgroundBrush, bounds);
        graphics.DrawLine(linePen, bounds.Left, bounds.Bottom - 1, bounds.Right, bounds.Bottom - 1);
        string headerText = (headerEventArgs.Header?.Text ?? string.Empty).ToUpperInvariant();
        TextRenderer.DrawText(graphics, headerText, ThemeFonts.Label, GetTextBounds(bounds), ThemeColors.Muted, CellFlags);
    }

    protected override void OnDrawSubItem(DrawListViewSubItemEventArgs subItemEventArgs)
    {
        if (subItemEventArgs.Item is not ListViewItem item || subItemEventArgs.Header is not ColumnHeader header)
        {
            return;
        }

        // For the first column Windows gives the bounds of the whole row: the right width is the one of the header.
        var cellBounds = new Rectangle(subItemEventArgs.Bounds.X, subItemEventArgs.Bounds.Y, header.Width, subItemEventArgs.Bounds.Height);
        bool isFirstColumn = subItemEventArgs.ColumnIndex == 0;
        using var backgroundBrush = new SolidBrush(item.Selected ? ThemeColors.Raised : ThemeColors.Display);
        subItemEventArgs.Graphics.FillRectangle(backgroundBrush, cellBounds);
        if (item.Selected && isFirstColumn)
        {
            using var selectionBrush = new SolidBrush(ThemeColors.Accent);
            subItemEventArgs.Graphics.FillRectangle(selectionBrush, cellBounds.X, cellBounds.Y, SelectionBarWidth, cellBounds.Height);
        }

        string cellText = subItemEventArgs.SubItem?.Text ?? string.Empty;
        Color textColor = item.Selected || isFirstColumn ? ThemeColors.Text : ThemeColors.Muted;
        TextRenderer.DrawText(subItemEventArgs.Graphics, cellText, Font, GetTextBounds(cellBounds), textColor, CellFlags);
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == CalculateClientAreaMessage)
        {
            RemoveHorizontalScrollBar();
        }

        base.WndProc(ref message);
        if (message.Msg != PaintMessage)
        {
            return;
        }

        ResizeFillColumnAfterPainting();
        if (Items.Count == 0)
        {
            DrawEmptyText();
        }
    }

    private static Rectangle GetTextBounds(Rectangle cellBounds)
    {
        return new Rectangle(cellBounds.X + CellPadding, cellBounds.Y, cellBounds.Width - (CellPadding * 2), cellBounds.Height);
    }

    private void DrawEmptyText()
    {
        using Graphics graphics = CreateGraphics();
        var textBounds = new Rectangle(CellPadding, RowHeight, ClientSize.Width - (CellPadding * 2), ClientSize.Height - RowHeight);
        TextRenderer.DrawText(graphics, emptyText, Font, textBounds, ThemeColors.Dim, EmptyTextFlags);
    }

    /// <summary>
    /// Windows adds or removes the vertical scroll bar while it repaints the list, without any
    /// notice: only after painting do we know the width left for the columns.
    /// The correction is postponed with BeginInvoke so that columns do not change while painting.
    /// </summary>
    private void ResizeFillColumnAfterPainting()
    {
        bool isWidthWrong = CalculateFillColumnWidth() is int fillWidth && Columns[fillColumnIndex].Width != fillWidth;
        if (!isWidthWrong || isFillColumnResizePending)
        {
            return;
        }

        isFillColumnResizePending = true;
        BeginInvoke(() =>
        {
            isFillColumnResizePending = false;
            ResizeFillColumn();
        });
    }

    private void ResizeFillColumn()
    {
        if (CalculateFillColumnWidth() is not int fillWidth || Columns[fillColumnIndex].Width == fillWidth)
        {
            return;
        }

        Columns[fillColumnIndex].Width = fillWidth;
    }

    /// <summary>
    /// The columns always fill the whole list, so the horizontal scroll bar is never needed.
    /// Windows shows it anyway when the vertical one appears, and never removes it again: its
    /// style is taken away every time Windows recalculates the area of the list.
    /// </summary>
    private void RemoveHorizontalScrollBar()
    {
        int style = GetWindowLong(Handle, WindowStyleIndex);
        bool hasHorizontalScrollBar = (style & HorizontalScrollBarStyle) != 0;
        if (hasHorizontalScrollBar)
        {
            _ = SetWindowLong(Handle, WindowStyleIndex, style & ~HorizontalScrollBarStyle);
        }
    }

    /// <returns>The right width for the column that widens; null if there is none or the list is not on screen yet.</returns>
    private int? CalculateFillColumnWidth()
    {
        if (fillColumnIndex < 0 || fillColumnIndex >= Columns.Count || !IsHandleCreated)
        {
            return null;
        }

        // The WinForms ClientSize is not updated when the scroll bar appears: we ask Windows.
        if (!GetClientRect(Handle, out NativeRectangle clientRectangle))
        {
            return null;
        }

        int otherColumnsWidth = Columns.Cast<ColumnHeader>().Where(column => column.Index != fillColumnIndex).Sum(column => column.Width);
        return Math.Max(MinimumFillColumnWidth, clientRectangle.Right - otherColumnsWidth);
    }

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr windowHandle, int index);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr windowHandle, int index, int newValue);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetClientRect(IntPtr windowHandle, out NativeRectangle rectangle);

    /// <summary>The Windows RECT structure; for the client area of a window Left and Top are zero.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRectangle
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }
}
