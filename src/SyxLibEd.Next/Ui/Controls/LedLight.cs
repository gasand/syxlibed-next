using System.Drawing.Drawing2D;
using SyxLibEd.Next.Ui.Theme;

namespace SyxLibEd.Next.Ui.Controls;

/// <summary>
/// A small LED like those of the website: gray when it is off, colored and with a glow
/// when it is on.
/// </summary>
public sealed class LedLight : Control
{
    private const int GlowDiameter = 16;
    private const int LightDiameter = 8;
    private const int GlowOpacity = 70;

    private Color? litColor;

    public LedLight()
    {
        Size = new Size(GlowDiameter, GlowDiameter);
        Anchor = AnchorStyles.Left;
        Margin = new Padding(0, 0, ThemeSpacing.ExtraSmall, 0);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    public void TurnOn(Color color)
    {
        litColor = color;
        Invalidate();
    }

    public void TurnOff()
    {
        litColor = null;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs paintEventArgs)
    {
        Graphics graphics = paintEventArgs.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Parent?.BackColor ?? ThemeColors.Background);
        if (litColor is Color color)
        {
            using var glowBrush = new SolidBrush(Color.FromArgb(GlowOpacity, color));
            graphics.FillEllipse(glowBrush, 0, 0, GlowDiameter - 1, GlowDiameter - 1);
        }

        int lightOffset = (GlowDiameter - LightDiameter) / 2;
        using var lightBrush = new SolidBrush(litColor ?? ThemeColors.Dim);
        graphics.FillEllipse(lightBrush, lightOffset, lightOffset, LightDiameter, LightDiameter);
    }
}
