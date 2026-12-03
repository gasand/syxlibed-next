using SyxLibEd.Next.Ui.Controls;
using SyxLibEd.Next.Ui.Theme;

namespace SyxLibEd.Next.Ui;

/// <summary>
/// The banner that appears under the header while waiting for the sign-in to be approved in
/// the browser (device flow): it shows the code to compare, in large type, and the address
/// where to approve it.
/// </summary>
public sealed class SignInCodeBanner : UserControl
{
    private readonly Label userCodeLabel = new()
    {
        AutoSize = true,
        Font = ThemeFonts.UserCode,
        ForeColor = ThemeColors.Accent,
        Anchor = AnchorStyles.Left,
        Margin = new Padding(0, 0, ThemeSpacing.Large, 0),
        UseMnemonic = false,
    };

    private readonly LinkLabel verificationLinkLabel = new()
    {
        AutoSize = true,
        Font = ThemeFonts.Status,
        LinkColor = ThemeColors.Accent,
        ActiveLinkColor = ThemeColors.Text,
        Anchor = AnchorStyles.Left,
        UseMnemonic = false,
    };

    public SignInCodeBanner()
    {
        Dock = DockStyle.Top;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Visible = false;
        BackColor = ThemeColors.Background;
        Padding = new Padding(ThemeSpacing.Medium, ThemeSpacing.Medium, ThemeSpacing.Medium, 0);
        Controls.Add(CreateSection());
    }

    /// <summary>The user clicked the address: the window opens the browser again.</summary>
    public event EventHandler? OpenBrowserRequested;

    public void ShowCode(string userCode, string verificationAddress)
    {
        userCodeLabel.Text = userCode;
        verificationLinkLabel.Text = $"Approve it at {verificationAddress}";
        Visible = true;
    }

    public void HideCode()
    {
        Visible = false;
    }

    private void OnCopyCodeClicked(object? sender, EventArgs eventArgs)
    {
        Clipboard.SetText(userCodeLabel.Text);
    }

    private void OnVerificationLinkClicked(object? sender, LinkLabelLinkClickedEventArgs eventArgs)
    {
        OpenBrowserRequested?.Invoke(this, EventArgs.Empty);
    }

    private SectionPanel CreateSection()
    {
        var section = new SectionPanel("Sign in: check this code in your browser")
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };
        var row = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = false };
        var copyCodeButton = new PadButton { Text = "Copy code", Margin = new Padding(0, 0, ThemeSpacing.Large, 0) };
        copyCodeButton.Click += OnCopyCodeClicked;
        verificationLinkLabel.LinkClicked += OnVerificationLinkClicked;
        row.Controls.AddRange([userCodeLabel, copyCodeButton, verificationLinkLabel]);
        section.Controls.Add(row);
        return section;
    }
}
