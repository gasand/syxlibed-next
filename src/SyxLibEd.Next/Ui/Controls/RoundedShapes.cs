using System.Drawing.Drawing2D;

namespace SyxLibEd.Next.Ui.Controls;

public static class RoundedShapes
{
    /// <summary>The outline of a rectangle with rounded corners. The caller disposes it.</summary>
    public static GraphicsPath CreateRectanglePath(Rectangle bounds, int cornerRadius)
    {
        int diameter = cornerRadius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}
