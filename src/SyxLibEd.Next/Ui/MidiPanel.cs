using SyxLibEd.Next.Midi;
using SyxLibEd.Next.Sysex;
using SyxLibEd.Next.Ui.Controls;
using SyxLibEd.Next.Ui.Theme;

namespace SyxLibEd.Next.Ui;

/// <summary>
/// MIDI commands: choice of the ports, sending the outgoing pane, listening on the input
/// port into the received pane, Identity Request.
/// </summary>
public sealed class MidiPanel : UserControl
{
    private const string NoOutputPortsText = "No MIDI output ports";
    private const string NoInputPortsText = "No MIDI input ports";
    private const int PortComboWidth = 240;
    private const int MaximumDelayInMilliseconds = 2000;
    private const int DelayStepInMilliseconds = 10;

    private readonly SysexPad outgoingPad;
    private readonly SysexPad receivedPad;
    private readonly SysexReceiver sysexReceiver = new();
    private readonly ThemedComboBox outputPortComboBox = new(PortComboWidth);
    private readonly ThemedComboBox inputPortComboBox = new(PortComboWidth);
    private readonly NumberStepper delayStepper;
    private readonly PadButton sendButton = new(PadButtonKind.Primary) { Text = "Send outgoing", Margin = new Padding(0, 0, ThemeSpacing.Large, 0) };
    private readonly PadButton identityRequestButton = new() { Text = "Identity Request" };
    private readonly PadButton listenButton = new(PadButtonKind.Toggle) { Text = "Listen" };

    public MidiPanel(SysexPad outgoingPad, SysexPad receivedPad, int delayBetweenMessagesInMilliseconds)
    {
        this.outgoingPad = outgoingPad;
        this.receivedPad = receivedPad;
        delayStepper = new NumberStepper(
            minimum: 0,
            maximum: MaximumDelayInMilliseconds,
            step: DelayStepInMilliseconds,
            initialValue: delayBetweenMessagesInMilliseconds);
        Controls.Add(CreateSection());
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        sysexReceiver.SysexBytesReceived += OnSysexBytesReceived;
    }

    public event EventHandler<string>? StatusReported;

    public async Task RefreshPortsAsync()
    {
        StopListening();
        await UserActionRunner.RunSynchronousActionAsync(FillPortLists, ReportStatus);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            sysexReceiver.Dispose();
        }

        base.Dispose(disposing);
    }

    private async void OnRefreshClicked(object? sender, EventArgs eventArgs)
    {
        await RefreshPortsAsync();
    }

    private async void OnSendClicked(object? sender, EventArgs eventArgs)
    {
        await UserActionRunner.RunAsync(SendOutgoingAsync, ReportStatus);
    }

    private async void OnIdentityRequestClicked(object? sender, EventArgs eventArgs)
    {
        await UserActionRunner.RunAsync(SendIdentityRequestAsync, ReportStatus);
    }

    private async void OnListenClicked(object? sender, EventArgs eventArgs)
    {
        if (sysexReceiver.IsListening)
        {
            StopListening();
            return;
        }

        await UserActionRunner.RunSynchronousActionAsync(StartListening, ReportStatus);
        ShowListeningState();
    }

    /// <summary>
    /// The bytes arrive on the thread of the MIDI driver: the pane is updated on the window thread.
    /// </summary>
    private void OnSysexBytesReceived(object? sender, byte[] bytes)
    {
        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }

        BeginInvoke(() => receivedPad.AppendBytes(bytes));
    }

    private async Task SendOutgoingAsync()
    {
        HexParseResult parseResult = outgoingPad.ReadBytes();
        string? problem = parseResult.ErrorMessage ?? OutgoingSysexValidator.FindProblem(parseResult.Bytes);
        if (problem is not null)
        {
            ReportStatus(problem);
            return;
        }

        if (outputPortComboBox.SelectedItem is not MidiPort outputPort)
        {
            ReportStatus("Select a MIDI output port first.");
            return;
        }

        IReadOnlyList<byte[]> messages = SysexStreamSplitter.Split(parseResult.Bytes);
        TimeSpan delay = TimeSpan.FromMilliseconds(delayStepper.Value);
        await SysexSender.SendAsync(outputPort, messages, delay, CancellationToken.None);
        ReportStatus($"Sent {messages.Count} message(s), {parseResult.Bytes.Length} bytes, to {outputPort.Name}.");
    }

    private async Task SendIdentityRequestAsync()
    {
        if (outputPortComboBox.SelectedItem is not MidiPort outputPort)
        {
            ReportStatus("Select a MIDI output port first.");
            return;
        }

        byte[] identityRequest = IdentityRequest.CreateMessage();
        await SysexSender.SendAsync(outputPort, [identityRequest], TimeSpan.Zero, CancellationToken.None);
        string hint = sysexReceiver.IsListening ? "the reply appears in the received pane." : "turn on Listen to see the reply.";
        ReportStatus($"Identity Request sent to {outputPort.Name}: {hint}");
    }

    private void StartListening()
    {
        if (inputPortComboBox.SelectedItem is not MidiPort inputPort)
        {
            ReportStatus("Select a MIDI input port first.");
            return;
        }

        sysexReceiver.StartListening(inputPort);
        ReportStatus($"Listening on {inputPort.Name}.");
    }

    private void StopListening()
    {
        if (!sysexReceiver.IsListening)
        {
            return;
        }

        sysexReceiver.StopListening();
        ShowListeningState();
        ReportStatus("Stopped listening.");
    }

    /// <summary>The LED of the Listen button follows the real state of the receiver, even when opening the port failed.</summary>
    private void ShowListeningState()
    {
        listenButton.SetLedOn(sysexReceiver.IsListening);
    }

    private void FillPortLists()
    {
        IReadOnlyList<MidiPort> outputPorts = MidiPorts.GetOutputPorts();
        IReadOnlyList<MidiPort> inputPorts = MidiPorts.GetInputPorts();
        FillPortComboBox(outputPortComboBox, outputPorts, NoOutputPortsText);
        FillPortComboBox(inputPortComboBox, inputPorts, NoInputPortsText);
        bool hasOutputPorts = outputPorts.Count > 0;
        sendButton.Enabled = hasOutputPorts;
        identityRequestButton.Enabled = hasOutputPorts;
        listenButton.Enabled = inputPorts.Count > 0;
        ReportStatus($"{outputPorts.Count} MIDI output port(s), {inputPorts.Count} MIDI input port(s).");
    }

    /// <summary>
    /// Without ports the box shows a text instead of an empty list, so it is clear at once
    /// why the buttons are disabled.
    /// </summary>
    private static void FillPortComboBox(ComboBox comboBox, IReadOnlyList<MidiPort> ports, string noPortsText)
    {
        comboBox.Items.Clear();
        comboBox.Enabled = ports.Count > 0;
        if (ports.Count == 0)
        {
            comboBox.Items.Add(noPortsText);
        }
        else
        {
            comboBox.Items.AddRange(ports.ToArray());
        }

        comboBox.SelectedIndex = 0;
    }

    private void ReportStatus(string message)
    {
        StatusReported?.Invoke(this, message);
    }

    /// <summary>
    /// Two fixed rows instead of a single one that wraps: a FlowLayoutPanel that sizes itself
    /// does not wrap, and the buttons would end up outside the window.
    /// </summary>
    private SectionPanel CreateSection()
    {
        var refreshButton = new PadButton { Text = "Refresh ports" };
        refreshButton.Click += OnRefreshClicked;
        sendButton.Click += OnSendClicked;
        identityRequestButton.Click += OnIdentityRequestClicked;
        listenButton.Click += OnListenClicked;
        FlowLayoutPanel portsToolbar = CreateToolbar(
            new FieldLabel("MIDI out"), outputPortComboBox, new FieldLabel("MIDI in"), inputPortComboBox, refreshButton);
        FlowLayoutPanel commandsToolbar = CreateToolbar(
            sendButton, new FieldLabel("Delay between messages (ms)"), delayStepper, listenButton, identityRequestButton);
        portsToolbar.Padding = new Padding(0, 0, 0, ThemeSpacing.Medium);
        var section = new SectionPanel("MIDI")
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };

        // With docking, the control added last ends up on top.
        section.Controls.Add(commandsToolbar);
        section.Controls.Add(portsToolbar);
        return section;
    }

    private static FlowLayoutPanel CreateToolbar(params Control[] controls)
    {
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = false };
        toolbar.Controls.AddRange(controls);
        return toolbar;
    }
}
