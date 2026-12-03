using System.Drawing.Drawing2D;
using SyxLibEd.Next.Ui.Theme;

namespace SyxLibEd.Next.Ui.Controls;

/// <summary>
/// The SysexDB button (the CSS class "pad" of the website): uppercase monospaced text,
/// rounded corners, orange for the main action. It paints itself because the standard
/// Windows buttons do not accept these colors.
/// </summary>
public sealed class PadButton : Button
{
    private const int HorizontalPadding = 12;
    private const int VerticalPadding = 7;
    private const int LedDiameter = 8;
    private const int LedGap = 8;
    private const double DisabledBlend = 0.55;
    private const double HoverBlend = 0.12;
    private const double PressedBlend = 0.25;
    private const TextFormatFlags TextFlags =
        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;

    private readonly PadButtonKind kind;
    private bool isHovered;
    private bool isPressed;
    private bool isLedOn;

    public PadButton(PadButtonKind kind = PadButtonKind.Secondary)
    {
        this.kind = kind;
        AutoSize = true;
        Font = kind == PadButtonKind.Primary ? ThemeFonts.PadPrimary : ThemeFonts.Pad;
        Margin = new Padding(0, 0, ThemeSpacing.Small, 0);
        Anchor = AnchorStyles.Left;
        Cursor = Cursors.Hand;
    }

    private bool HasLed => kind == PadButtonKind.Toggle;

    private string DisplayText => Text.ToUpperInvariant();

    private Color SurroundingColor => Parent?.BackColor ?? ThemeColors.Background;

    /// <summary>Turns the LED of a Toggle button on or off.</summary>
    public void SetLedOn(bool isOn)
    {
        isLedOn = isOn;
        Invalidate();
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        Size textSize = TextRenderer.MeasureText(DisplayText, Font, Size.Empty, TextFlags);
        int ledWidth = HasLed ? LedDiameter + LedGap : 0;
        return new Size(textSize.Width + ledWidth + (HorizontalPadding * 2), textSize.Height + (VerticalPadding * 2));
    }

    protected override void OnMouseEnter(EventArgs eventArgs)
    {
        isHovered = true;
        Invalidate();
        base.OnMouseEnter(eventArgs);
    }

    protected override void OnMouseLeave(EventArgs eventArgs)
    {
        isHovered = false;
        isPressed = false;
        Invalidate();
        base.OnMouseLeave(eventArgs);
    }

    protected override void OnMouseDown(MouseEventArgs mouseEventArgs)
    {
        isPressed = true;
        Invalidate();
        base.OnMouseDown(mouseEventArgs);
    }

    protected override void OnMouseUp(MouseEventArgs mouseEventArgs)
    {
        isPressed = false;
        Invalidate();
        base.OnMouseUp(mouseEventArgs);
    }

    protected override void OnPaint(PaintEventArgs paintEventArgs)
    {
        Graphics graphics = paintEventArgs.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(SurroundingColor);
        DrawSurface(graphics);
        Rectangle textBounds = ClientRectangle;
        if (HasLed)
        {
            DrawLed(graphics);
            int ledWidth = LedDiameter + LedGap;
            textBounds = new Rectangle(HorizontalPadding + ledWidth, 0, Width - (HorizontalPadding * 2) - ledWidth, Height);
        }

        TextRenderer.DrawText(graphics, DisplayText, Font, textBounds, WhenDisabledFade(GetTextColor()), TextFlags);
    }

    private void DrawSurface(Graphics graphics)
    {
        var surfaceBounds = new Rectangle(0, 0, Width - 1, Height - 1);
        using GraphicsPath surfacePath = RoundedShapes.CreateRectanglePath(surfaceBounds, ThemeSpacing.CornerRadius);
        using var fillBrush = new SolidBrush(WhenDisabledFade(GetFillColor()));
        using var borderPen = new Pen(WhenDisabledFade(GetBorderColor()), ThemeSpacing.BorderWidth);
        graphics.FillPath(fillBrush, surfacePath);
        graphics.DrawPath(borderPen, surfacePath);
    }

    private void DrawLed(Graphics graphics)
    {
        Color ledColor = isLedOn ? ThemeColors.LedOk : ThemeColors.Dim;
        var ledBounds = new Rectangle(HorizontalPadding, (Height - LedDiameter) / 2, LedDiameter, LedDiameter);
        using var ledBrush = new SolidBrush(WhenDisabledFade(ledColor));
        graphics.FillEllipse(ledBrush, ledBounds);
    }

    private Color GetFillColor()
    {
        Color restingColor = kind == PadButtonKind.Primary ? ThemeColors.Accent : ThemeColors.Raised;
        if (isPressed)
        {
            return ThemeColors.Blend(restingColor, ThemeColors.Display, PressedBlend);
        }

        return isHovered ? ThemeColors.Blend(restingColor, ThemeColors.Text, HoverBlend) : restingColor;
    }

    private Color GetBorderColor()
    {
        if (kind == PadButtonKind.Primary)
        {
            return GetFillColor();
        }

        if (isLedOn)
        {
            return ThemeColors.LedOk;
        }

        return isHovered || Focused ? ThemeColors.Dim : ThemeColors.Line;
    }

    private Color GetTextColor()
    {
        if (kind == PadButtonKind.Primary)
        {
            return ThemeColors.AccentInk;
        }

        return isLedOn ? ThemeColors.LedOk : ThemeColors.Text;
    }

    /// <summary>A disabled button has the same colors, faded towards the background (on the website: 50% opacity).</summary>
    private Color WhenDisabledFade(Color color)
    {
        return Enabled ? color : ThemeColors.Blend(color, SurroundingColor, DisabledBlend);
    }
}
