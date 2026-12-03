using SyxLibEd.Next.Ui.Controls;
using SyxLibEd.Next.Ui.Theme;

namespace SyxLibEd.Next.Ui;

/// <summary>
/// Creation of the controls of the main window, written by hand instead of with the Visual
/// Studio designer: it is short and reads from top to bottom like the window.
/// </summary>
public sealed partial class MainForm
{
    private const string WindowTitle = "SyxLibEd.Next - SysexDB API test client";
    private const string ProductWordmark = "SYXLIBED.NEXT";
    private const string ProductTagline = "SysexDB API test client";
    private const string IconResourceName = "SyxLibEd.Next.ico";
    private const int WindowWidth = 1280;
    private const int WindowHeight = 900;
    private const int CatalogAreaHeight = 330;
    private const int HeaderHeight = 56;
    private const int StatusBarHeight = 30;
    private const int SectionsGap = 8;
    private const float FullWidthPercent = 100f;

    private readonly SysexPad outgoingPad;
    private readonly SysexPad receivedPad;
    private readonly CatalogPanel catalogPanel;
    private readonly MidiPanel midiPanel;
    private readonly SignInCodeBanner signInCodeBanner = new();
    private readonly PadButton signInButton = new(PadButtonKind.Primary) { Text = "Sign in", Margin = Padding.Empty };
    private readonly LedLight userStatusLed = new();
    private readonly Label userStatusLabel = CreateBarLabel(ThemeColors.Text);
    private readonly Label statusTimeLabel = CreateBarLabel(ThemeColors.Dim);
    private readonly Label statusMessageLabel = new()
    {
        Dock = DockStyle.Fill,
        AutoEllipsis = true,
        TextAlign = ContentAlignment.MiddleLeft,
        Font = ThemeFonts.Status,
        ForeColor = ThemeColors.Muted,
        UseMnemonic = false,
    };

    protected override void OnHandleCreated(EventArgs eventArgs)
    {
        base.OnHandleCreated(eventArgs);
        WindowTheming.UseDarkTitleBar(Handle);
    }

    private void BuildLayout()
    {
        Text = WindowTitle;
        Icon = LoadApplicationIcon();
        BackColor = ThemeColors.Background;
        ForeColor = ThemeColors.Text;
        Font = ThemeFonts.Body;
        // The sizes are meant for a screen at 100% and grow with the density of the screen.
        // On small screens the window must not go outside the visible area.
        Rectangle workingArea = Screen.FromPoint(Cursor.Position).WorkingArea;
        Size preferredSize = LogicalToDeviceUnits(new Size(WindowWidth, WindowHeight));
        Size = new Size(Math.Min(preferredSize.Width, workingArea.Width), Math.Min(preferredSize.Height, workingArea.Height));
        StartPosition = FormStartPosition.CenterScreen;
        AcceptButton = catalogPanel.SearchButton;
        catalogPanel.Dock = DockStyle.Fill;
        midiPanel.Dock = DockStyle.Top;
        signInCodeBanner.OpenBrowserRequested += OnOpenBrowserRequested;

        // The order matters: with WinForms docking, the control added last is laid out first.
        Controls.Add(CreateContentArea());
        Controls.Add(signInCodeBanner);
        Controls.Add(CreateHeaderBar());
        Controls.Add(CreateStatusBar());
    }

    /// <summary>The icon is the same as the executable's, embedded in the program (see the .csproj file).</summary>
    private static Icon LoadApplicationIcon()
    {
        using Stream? iconStream = typeof(MainForm).Assembly.GetManifestResourceStream(IconResourceName);
        if (iconStream is null)
        {
            throw new InvalidOperationException($"The embedded resource {IconResourceName} is missing.");
        }

        return new Icon(iconStream);
    }

    /// <summary>Header like the one of the website: logo and name on the left; site, user and sign-in on the right.</summary>
    private Panel CreateHeaderBar()
    {
        var headerBar = new Panel { Dock = DockStyle.Top, Height = LogicalToDeviceUnits(HeaderHeight), BackColor = ThemeColors.Panel };
        var wordmarkLabel = new Label
        {
            Text = ProductWordmark,
            AutoSize = true,
            Font = ThemeFonts.Wordmark,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 0, ThemeSpacing.Large, 0),
            UseMnemonic = false,
        };
        var siteLabel = new FieldLabel(settings.SiteAddress) { Margin = new Padding(0, 0, ThemeSpacing.Large, 0) };
        signInButton.Click += OnSignInButtonClicked;
        Control[] leftControls = [new LogoMark(), wordmarkLabel, new FieldLabel(ProductTagline)];
        Control[] rightControls = [siteLabel, userStatusLed, userStatusLabel, signInButton];
        headerBar.Controls.Add(CreateBarRow(leftControls, rightControls));
        headerBar.Controls.Add(CreateBarLine(DockStyle.Bottom));
        return headerBar;
    }

    private Panel CreateStatusBar()
    {
        var statusBar = new Panel { Dock = DockStyle.Bottom, Height = LogicalToDeviceUnits(StatusBarHeight), BackColor = ThemeColors.Panel };
        TableLayoutPanel row = CreateBarRow([statusTimeLabel], []);
        row.Controls.Add(statusMessageLabel, column: 1, row: 0);
        statusBar.Controls.Add(row);
        statusBar.Controls.Add(CreateBarLine(DockStyle.Top));
        return statusBar;
    }

    /// <summary>
    /// A row with some controls on the left, others on the right and, in between, a column that
    /// takes the free space. Used by both the header and the status bar.
    /// </summary>
    private static TableLayoutPanel CreateBarRow(Control[] leftControls, Control[] rightControls)
    {
        var row = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 1,
            ColumnCount = leftControls.Length + 1 + rightControls.Length,
            Padding = new Padding(ThemeSpacing.Large, 0, ThemeSpacing.Large, 0),
        };
        row.RowStyles.Add(new RowStyle(SizeType.Percent, FullWidthPercent));
        foreach (Control control in leftControls)
        {
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.Controls.Add(control, row.ColumnStyles.Count - 1, 0);
        }

        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, FullWidthPercent));
        foreach (Control control in rightControls)
        {
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.Controls.Add(control, row.ColumnStyles.Count - 1, 0);
        }

        return row;
    }

    private static Panel CreateBarLine(DockStyle dock)
    {
        return new Panel { Dock = dock, Height = ThemeSpacing.BorderWidth, BackColor = ThemeColors.Line };
    }

    private static Label CreateBarLabel(Color textColor)
    {
        return new Label
        {
            AutoSize = true,
            Font = ThemeFonts.Status,
            ForeColor = textColor,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 0, ThemeSpacing.Large, 0),
            UseMnemonic = false,
        };
    }

    private Panel CreateContentArea()
    {
        var contentArea = new Panel { Dock = DockStyle.Fill, Padding = new Padding(ThemeSpacing.Medium) };
        contentArea.Controls.Add(CreateMainSplit());
        return contentArea;
    }

    private SplitContainer CreateMainSplit()
    {
        var mainSplit = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterWidth = SectionsGap, TabStop = false };
        var gapBelowMidiPanel = new Panel { Dock = DockStyle.Top, Height = SectionsGap };
        mainSplit.Panel1.Controls.Add(catalogPanel);
        mainSplit.Panel2.Controls.Add(CreatePadsSplit());
        mainSplit.Panel2.Controls.Add(gapBelowMidiPanel);
        mainSplit.Panel2.Controls.Add(midiPanel);
        mainSplit.HandleCreated += (sender, eventArgs) => mainSplit.SplitterDistance = LogicalToDeviceUnits(CatalogAreaHeight);
        return mainSplit;
    }

    private SplitContainer CreatePadsSplit()
    {
        var padsSplit = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterWidth = SectionsGap, TabStop = false };
        outgoingPad.Dock = DockStyle.Fill;
        receivedPad.Dock = DockStyle.Fill;
        padsSplit.Panel1.Controls.Add(outgoingPad);
        padsSplit.Panel2.Controls.Add(receivedPad);
        padsSplit.SizeChanged += (sender, eventArgs) => padsSplit.SplitterDistance = padsSplit.Width / 2;
        return padsSplit;
    }
}
