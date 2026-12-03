namespace SyxLibEd.Next.Sysex;

/// <summary>
/// Checks that the bytes of the outgoing pane can be sent as SysEx.
/// </summary>
public static class OutgoingSysexValidator
{
    /// <returns>The problem to show to the user, or null if the bytes can be sent.</returns>
    public static string? FindProblem(IReadOnlyList<byte> bytes)
    {
        if (bytes.Count == 0)
        {
            return "The outgoing message is empty.";
        }

        if (bytes[0] != MidiBytes.SysexStart)
        {
            return "The outgoing message must start with F0.";
        }

        if (bytes[^1] != MidiBytes.SysexEnd)
        {
            return "The outgoing message must end with F7.";
        }

        return null;
    }
}
