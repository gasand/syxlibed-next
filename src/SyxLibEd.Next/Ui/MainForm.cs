using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using SyxLibEd.Next.Api;
using SyxLibEd.Next.Authentication;
using SyxLibEd.Next.Sysex;
using SyxLibEd.Next.Ui.Theme;

namespace SyxLibEd.Next.Ui;

/// <summary>
/// Main window: sign-in and catalog at the top, the two panes (outgoing and received) with
/// the MIDI commands at the bottom. The controls are created in MainForm.Layout.cs.
/// </summary>
public sealed partial class MainForm : Form
{
    private const string TimeFormat = "HH:mm:ss";

    private readonly AppSettings settings;
    private readonly SysexDbApiClient apiClient;
    private readonly UserSession userSession;
    private readonly DeviceFlowLogin deviceFlowLogin;

    /// <summary>Set only while waiting for the sign-in to be approved in the browser.</summary>
    private CancellationTokenSource? signInCancellation;

    private string? verificationAddress;

    public MainForm(AppSettings settings, SysexDbApiClient apiClient, UserSession userSession, DeviceFlowLogin deviceFlowLogin)
    {
        this.settings = settings;
        this.apiClient = apiClient;
        this.userSession = userSession;
        this.deviceFlowLogin = deviceFlowLogin;
        outgoingPad = new SysexPad("Outgoing message (to send)", isEditable: true);
        receivedPad = new SysexPad("Received message", isEditable: false);
        catalogPanel = new CatalogPanel(apiClient, userSession);
        midiPanel = new MidiPanel(outgoingPad, receivedPad, settings.DelayBetweenMessagesInMilliseconds);
        BuildLayout();
        AddPadButtons();
        ConnectStatusReports();
        Load += OnFormLoad;
    }

    private async void OnFormLoad(object? sender, EventArgs eventArgs)
    {
        ShowSignedOut();
        await midiPanel.RefreshPortsAsync();
        bool isRestored = await UserActionRunner.RunAsync(RestoreSignInAsync, ShowStatus);
        if (!isRestored && userSession.IsSignedIn)
        {
            // Saved sign-in but the site cannot be reached: the token is kept and the next call tries again.
            ShowUserStatus("Signed in (profile not loaded)", ThemeColors.LedWarn);
            UpdateSignInButton();
        }
    }

    private async void OnSignInButtonClicked(object? sender, EventArgs eventArgs)
    {
        if (signInCancellation is not null)
        {
            signInCancellation.Cancel();
            return;
        }

        Func<Task> action = userSession.IsSignedIn ? SignOutAsync : SignInWithDeviceFlowAsync;
        await UserActionRunner.RunAsync(action, ShowStatus);
    }

    private void OnOpenBrowserRequested(object? sender, EventArgs eventArgs)
    {
        if (verificationAddress is not null)
        {
            OpenInBrowser(verificationAddress);
        }
    }

    private void OnSysexDownloaded(object? sender, byte[] content)
    {
        outgoingPad.SetBytes(content);
    }

    /// <summary>The event can come from a call that is not on the window thread.</summary>
    private void OnSessionExpired(object? sender, EventArgs eventArgs)
    {
        if (InvokeRequired)
        {
            BeginInvoke(ShowSignedOut);
            return;
        }

        ShowSignedOut();
    }

    private void OnStatusReported(object? sender, string message)
    {
        ShowStatus(message);
    }

    private async Task RestoreSignInAsync()
    {
        bool isRestored = await userSession.TryRestoreAsync(CancellationToken.None);
        if (isRestored)
        {
            await ShowSignedInUserAsync(CancellationToken.None);
        }
    }

    /// <summary>
    /// Device flow: the site gives a code, the user approves it in the browser, meanwhile we wait.
    /// The button becomes "Cancel sign-in" until the wait is over.
    /// </summary>
    private async Task SignInWithDeviceFlowAsync()
    {
        using var cancellation = new CancellationTokenSource();
        signInCancellation = cancellation;
        signInButton.Text = "Cancel sign-in";
        try
        {
            DeviceAuthorizationResponse authorization = await deviceFlowLogin.StartAsync(cancellation.Token);
            ShowUserCode(authorization);
            TokenResponse tokens = await deviceFlowLogin.WaitForApprovalAsync(authorization, cancellation.Token);
            await userSession.SignInAsync(tokens, cancellation.Token);
            await ShowSignedInUserAsync(cancellation.Token);
        }
        finally
        {
            signInCancellation = null;
            HideUserCode();
            UpdateSignInButton();
        }
    }

    private async Task SignOutAsync()
    {
        try
        {
            await userSession.SignOutAsync(CancellationToken.None);
            ShowStatus("Signed out.");
        }
        finally
        {
            ShowSignedOut();
        }
    }

    private async Task ShowSignedInUserAsync(CancellationToken cancellationToken)
    {
        UserProfileResponse profile = await apiClient.GetMyProfileAsync(cancellationToken);
        ShowUserStatus($"Signed in as {profile.UserName}", ThemeColors.LedOk);
        UpdateSignInButton();
        ShowStatus($"Signed in to {settings.SiteAddress} as {profile.UserName}.");
    }

    private void ShowSignedOut()
    {
        ShowUserStatus("Not signed in", ledColor: null);
        UpdateSignInButton();
    }

    /// <param name="ledColor">The color of the LED next to the name; null turns it off.</param>
    private void ShowUserStatus(string text, Color? ledColor)
    {
        userStatusLabel.Text = text;
        if (ledColor is Color color)
        {
            userStatusLed.TurnOn(color);
            return;
        }

        userStatusLed.TurnOff();
    }

    private void UpdateSignInButton()
    {
        signInButton.Text = userSession.IsSignedIn ? "Sign out" : "Sign in";
    }

    private void ShowUserCode(DeviceAuthorizationResponse authorization)
    {
        verificationAddress = authorization.VerificationUriComplete ?? authorization.VerificationUri;
        signInCodeBanner.ShowCode(authorization.UserCode, authorization.VerificationUri);
        ShowStatus($"Waiting for approval of code {authorization.UserCode} in the browser...");
        OpenInBrowser(verificationAddress);
    }

    private void HideUserCode()
    {
        verificationAddress = null;
        signInCodeBanner.HideCode();
    }

    private void OpenInBrowser(string address)
    {
        try
        {
            Process.Start(new ProcessStartInfo(address) { UseShellExecute = true });
        }
        catch (Win32Exception)
        {
            // No browser is associated (it happens on servers): the address stays written in the window.
            ShowStatus($"Could not open the browser: open {address} yourself.");
        }
    }

    private void CopyReceivedToOutgoing()
    {
        HexParseResult receivedBytes = receivedPad.ReadBytes();
        outgoingPad.SetBytes(receivedBytes.Bytes);
        ShowStatus($"Copied {receivedBytes.Bytes.Length} received bytes to the outgoing pane.");
    }

    private void ShowStatus(string message)
    {
        statusTimeLabel.Text = DateTime.Now.ToString(TimeFormat, CultureInfo.InvariantCulture);
        statusMessageLabel.Text = message;
    }

    private void AddPadButtons()
    {
        outgoingPad.AddButton("Open .syx file...", async (sender, eventArgs) => await UserActionRunner.RunAsync(outgoingPad.OpenFileAsync, ShowStatus));
        outgoingPad.AddButton("Save...", async (sender, eventArgs) => await UserActionRunner.RunAsync(outgoingPad.SaveToFileAsync, ShowStatus));
        outgoingPad.AddButton("Clear", (sender, eventArgs) => outgoingPad.Clear());
        receivedPad.AddButton("Copy received to outgoing", (sender, eventArgs) => CopyReceivedToOutgoing());
        receivedPad.AddButton("Save received...", async (sender, eventArgs) => await UserActionRunner.RunAsync(receivedPad.SaveToFileAsync, ShowStatus));
        receivedPad.AddButton("Clear", (sender, eventArgs) => receivedPad.Clear());
    }

    private void ConnectStatusReports()
    {
        catalogPanel.StatusReported += OnStatusReported;
        catalogPanel.SysexDownloaded += OnSysexDownloaded;
        midiPanel.StatusReported += OnStatusReported;
        outgoingPad.StatusReported += OnStatusReported;
        receivedPad.StatusReported += OnStatusReported;
        userSession.SessionExpired += OnSessionExpired;
    }
}
