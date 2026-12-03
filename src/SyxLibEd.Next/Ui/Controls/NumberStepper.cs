using System.Globalization;
using SyxLibEd.Next.Ui.Theme;

namespace SyxLibEd.Next.Ui.Controls;

/// <summary>
/// A box for a whole number with minus and plus buttons. It replaces NumericUpDown, whose
/// arrows stay light even with the dark colors.
/// </summary>
public sealed class NumberStepper : UserControl
{
    private const int TextBoxWidth = 64;

    private readonly int minimum;
    private readonly int maximum;
    private readonly int step;
    private readonly TextBox textBox = new()
    {
        BorderStyle = BorderStyle.None,
        BackColor = ThemeColors.Display,
        ForeColor = ThemeColors.Text,
        Font = ThemeFonts.Hex,
        TextAlign = HorizontalAlignment.Right,
    };

    private int currentValue;

    public NumberStepper(int minimum, int maximum, int step, int initialValue)
    {
        this.minimum = minimum;
        this.maximum = maximum;
        this.step = step;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Anchor = AnchorStyles.Left;
        Margin = new Padding(0, 0, ThemeSpacing.Large, 0);
        Controls.Add(CreateLayout());
        ShowValue(initialValue);
        textBox.Leave += OnTextBoxLeave;
    }

    /// <summary>The value written in the box, brought back within the limits.</summary>
    public int Value
    {
        get
        {
            AcceptTypedText();
            return currentValue;
        }
    }

    private void OnTextBoxLeave(object? sender, EventArgs eventArgs)
    {
        AcceptTypedText();
    }

    /// <summary>If the box does not hold a number, the last valid value comes back.</summary>
    private void AcceptTypedText()
    {
        bool isNumber = int.TryParse(textBox.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int typedValue);
        ShowValue(isNumber ? typedValue : currentValue);
    }

    private void ChangeBy(int amount)
    {
        AcceptTypedText();
        ShowValue(currentValue + amount);
    }

    private void ShowValue(int value)
    {
        currentValue = Math.Clamp(value, minimum, maximum);
        textBox.Text = currentValue.ToString(CultureInfo.InvariantCulture);
    }

    private FlowLayoutPanel CreateLayout()
    {
        var layout = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Margin = Padding.Empty };
        DisplayFrame textFrame = DisplayFrame.CreateForSingleLine(textBox, TextBoxWidth);
        textFrame.Margin = new Padding(0, 0, ThemeSpacing.ExtraSmall, 0);
        var decreaseButton = new PadButton { Text = "-", Margin = new Padding(0, 0, ThemeSpacing.ExtraSmall, 0) };
        var increaseButton = new PadButton { Text = "+", Margin = Padding.Empty };
        decreaseButton.Click += (sender, eventArgs) => ChangeBy(-step);
        increaseButton.Click += (sender, eventArgs) => ChangeBy(step);
        layout.Controls.AddRange([textFrame, decreaseButton, increaseButton]);
        return layout;
    }
}
