namespace SyxLibEd.Next.Sysex;

/// <summary>
/// Analysis of a whole stream of bytes: the messages found and how many bytes were outside any message.
/// </summary>
public sealed record SysexAnalysis(IReadOnlyList<SysexMessageAnalysis> Messages, int TotalLength)
{
    public int BytesOutsideMessages => TotalLength - Messages.Sum(message => message.Length);
}
