using NAudio;
using NAudio.Midi;

namespace SyxLibEd.Next.Midi;

/// <summary>
/// Listens on a MIDI input port and passes on the SysEx bytes that arrive.
/// </summary>
public sealed class SysexReceiver : IDisposable
{
    /// <summary>
    /// A dump longer than one buffer arrives split over several consecutive buffers: this is why
    /// the event carries pieces of the stream and the receiver appends them, instead of treating
    /// each piece as a whole message.
    /// </summary>
    private const int SysexBufferSize = 64 * 1024;

    /// <summary>Several buffers ready, so that while one is being emptied the driver can fill the next.</summary>
    private const int SysexBufferCount = 8;

    private MidiIn? midiInput;

    /// <summary>
    /// Raised on the thread of the MIDI driver, not on the window thread.
    /// </summary>
    public event EventHandler<byte[]>? SysexBytesReceived;

    public bool IsListening => midiInput is not null;

    /// <exception cref="MmException">The port does not exist or is already in use by another program.</exception>
    public void StartListening(MidiPort inputPort)
    {
        StopListening();
        var input = new MidiIn(inputPort.Index);
        try
        {
            input.CreateSysexBuffers(SysexBufferSize, SysexBufferCount);
            input.SysexMessageReceived += OnSysexMessageReceived;
            input.Start();
        }
        catch (MmException)
        {
            // The port is already open: it must be closed before passing the error on to the caller.
            input.Dispose();
            throw;
        }

        midiInput = input;
    }

    public void StopListening()
    {
        if (midiInput is null)
        {
            return;
        }

        midiInput.SysexMessageReceived -= OnSysexMessageReceived;
        midiInput.Stop();
        midiInput.Dispose();
        midiInput = null;
    }

    public void Dispose()
    {
        StopListening();
    }

    private void OnSysexMessageReceived(object? sender, MidiInSysexMessageEventArgs eventArgs)
    {
        byte[] bytes = eventArgs.SysexBytes;
        if (bytes.Length == 0)
        {
            return;
        }

        SysexBytesReceived?.Invoke(this, bytes);
    }
}
