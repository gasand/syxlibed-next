using NAudio.Midi;

namespace SyxLibEd.Next.Midi;

/// <summary>
/// Sends SysEx messages to a MIDI output port.
/// </summary>
public static class SysexSender
{
    /// <summary>
    /// Sends the messages one at a time with a pause between them: many instruments have a small
    /// buffer and lose data if the messages of a dump arrive back to back.
    /// The port is open only while sending, so it stays free for other programs.
    /// </summary>
    /// <exception cref="NAudio.MmException">The port cannot be opened or the driver refuses the message.</exception>
    public static async Task SendAsync(
        MidiPort outputPort,
        IReadOnlyList<byte[]> messages,
        TimeSpan delayBetweenMessages,
        CancellationToken cancellationToken)
    {
        using var midiOutput = new MidiOut(outputPort.Index);
        for (int index = 0; index < messages.Count; index++)
        {
            bool isFirstMessage = index == 0;
            if (!isFirstMessage)
            {
                await Task.Delay(delayBetweenMessages, cancellationToken);
            }

            byte[] message = messages[index];
            // SendBuffer waits for the driver: off the window thread, a long dump does not freeze the window.
            await Task.Run(() => midiOutput.SendBuffer(message), cancellationToken);
        }
    }
}
