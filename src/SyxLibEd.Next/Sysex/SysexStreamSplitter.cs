namespace SyxLibEd.Next.Sysex;

/// <summary>
/// Splits a stream of bytes (a .syx file, or what arrives from the MIDI port) into the single F0 ... F7 messages.
/// </summary>
public static class SysexStreamSplitter
{
    /// <summary>
    /// Bytes outside a message are discarded. A message without the final F7 (cut short by a
    /// new F0 or by the end of the stream) is kept as it is: the analysis reports it as
    /// incomplete instead of making it disappear.
    /// </summary>
    public static IReadOnlyList<byte[]> Split(IReadOnlyList<byte> stream)
    {
        var messages = new List<byte[]>();
        List<byte>? currentMessage = null;
        foreach (byte value in stream)
        {
            if (value == MidiBytes.SysexStart)
            {
                AddIfStarted(messages, currentMessage);
                currentMessage = [value];
                continue;
            }

            if (currentMessage is null)
            {
                continue;
            }

            currentMessage.Add(value);
            if (value == MidiBytes.SysexEnd)
            {
                messages.Add(currentMessage.ToArray());
                currentMessage = null;
            }
        }

        AddIfStarted(messages, currentMessage);
        return messages;
    }

    private static void AddIfStarted(List<byte[]> messages, List<byte>? currentMessage)
    {
        if (currentMessage is not null)
        {
            messages.Add(currentMessage.ToArray());
        }
    }
}
