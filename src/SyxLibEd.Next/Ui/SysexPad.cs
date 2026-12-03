using SyxLibEd.Next.Sysex;
using SyxLibEd.Next.Ui.Controls;
using SyxLibEd.Next.Ui.Theme;

namespace SyxLibEd.Next.Ui;

/// <summary>
/// A pane with the bytes of a message in hexadecimal and, below, their analysis.
/// The same control is used for the message to send (editable) and for the received one.
/// It takes up the idea of the SysexPad control of the old VB6 SyxLibEd.
/// </summary>
public sealed class SysexPad : UserControl
{
    private const string SyxFileFilter = "SysEx files (*.syx)|*.syx|All files (*.*)|*.*";
    private const string SyxFileExtension = "syx";
    private const int TextPadding = 8;
    private const float HexAreaPercent = 65f;
    private const float AnalysisAreaPercent = 35f;

    private readonly TextBox hexTextBox;
    private readonly TextBox analysisTextBox;
    private readonly FlowLayoutPanel buttonPanel;
    private readonly SectionPanel section;

    public SysexPad(string title, bool isEditable)
    {
        hexTextBox = CreateHexTextBox(isEditable);
        analysisTextBox = CreateAnalysisTextBox();
        buttonPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Margin = Padding.Empty };
        section = new SectionPanel(title) { Dock = DockStyle.Fill };
        section.Controls.Add(CreateLayout());
        Controls.Add(section);
        hexTextBox.TextChanged += OnHexTextChanged;
    }

    public event EventHandler<string>? StatusReported;

    public void AddButton(string text, EventHandler onClick)
    {
        var button = new PadButton { Text = text, Margin = new Padding(0, 0, ThemeSpacing.Small, ThemeSpacing.Small) };
        button.Click += onClick;
        buttonPanel.Controls.Add(button);
    }

    public HexParseResult ReadBytes()
    {
        return HexParser.Parse(hexTextBox.Text);
    }

    public void SetBytes(IReadOnlyList<byte> bytes)
    {
        hexTextBox.Text = HexFormatter.Format(bytes);
    }

    /// <summary>The bytes that arrive from the MIDI port are appended to those already received.</summary>
    public void AppendBytes(IReadOnlyList<byte> bytes)
    {
        byte[] allBytes = [.. ReadBytes().Bytes, .. bytes];
        SetBytes(allBytes);
        hexTextBox.SelectionStart = hexTextBox.TextLength;
        hexTextBox.ScrollToCaret();
    }

    public void Clear()
    {
        hexTextBox.Clear();
    }

    public async Task OpenFileAsync()
    {
        using var dialog = new OpenFileDialog { Filter = SyxFileFilter, Title = "Open SysEx file" };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        byte[] bytes = await File.ReadAllBytesAsync(dialog.FileName);
        SetBytes(bytes);
        ReportStatus($"Opened {Path.GetFileName(dialog.FileName)} ({bytes.Length} bytes).");
    }

    public async Task SaveToFileAsync()
    {
        HexParseResult parseResult = ReadBytes();
        if (!parseResult.IsValid || parseResult.Bytes.Length == 0)
        {
            ReportStatus(parseResult.ErrorMessage ?? "There is nothing to save.");
            return;
        }

        using var dialog = new SaveFileDialog { Filter = SyxFileFilter, DefaultExt = SyxFileExtension, Title = "Save SysEx file" };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        await File.WriteAllBytesAsync(dialog.FileName, parseResult.Bytes);
        ReportStatus($"Saved {Path.GetFileName(dialog.FileName)} ({parseResult.Bytes.Length} bytes).");
    }

    private void OnHexTextChanged(object? sender, EventArgs eventArgs)
    {
        HexParseResult parseResult = ReadBytes();
        analysisTextBox.ForeColor = parseResult.IsValid ? ThemeColors.Muted : ThemeColors.LedBad;
        if (!parseResult.IsValid)
        {
            section.SetCaption("Not valid");
            analysisTextBox.Text = parseResult.ErrorMessage;
            return;
        }

        bool isEmpty = parseResult.Bytes.Length == 0;
        section.SetCaption(isEmpty ? string.Empty : $"{parseResult.Bytes.Length} bytes");
        analysisTextBox.Text = isEmpty ? string.Empty : SysexAnalysisReport.Write(SysexMessageAnalyzer.Analyze(parseResult.Bytes));
    }

    private void ReportStatus(string message)
    {
        StatusReported?.Invoke(this, message);
    }

    private TableLayoutPanel CreateLayout()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, HexAreaPercent));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, AnalysisAreaPercent));
        layout.Controls.Add(buttonPanel);
        layout.Controls.Add(CreateFrame(hexTextBox, bottomMargin: ThemeSpacing.Small));
        layout.Controls.Add(CreateFrame(analysisTextBox, bottomMargin: 0));
        return layout;
    }

    private static DisplayFrame CreateFrame(TextBox textBox, int bottomMargin)
    {
        // The scroll bars are painted by Windows: we ask for dark ones as soon as the box exists.
        textBox.HandleCreated += (sender, eventArgs) => WindowTheming.UseDarkScrollBars(textBox.Handle);
        return new DisplayFrame(textBox, TextPadding)
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, bottomMargin),
        };
    }

    private static TextBox CreateHexTextBox(bool isEditable)
    {
        return new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            WordWrap = true,
            ReadOnly = !isEditable,
            HideSelection = false,
            MaxLength = 0,
            BorderStyle = BorderStyle.None,
            BackColor = ThemeColors.Display,
            ForeColor = ThemeColors.Text,
            Font = ThemeFonts.Hex,
        };
    }

    private static TextBox CreateAnalysisTextBox()
    {
        return new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            WordWrap = true,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = ThemeColors.Display,
            ForeColor = ThemeColors.Muted,
            Font = ThemeFonts.Analysis,
        };
    }
}
