namespace SyxLibEd.Next.Sysex;

/// <summary>
/// Analyzes received or loaded bytes: splits the messages and for each one reads the length,
/// the Manufacturer ID, the Roland checksum and the Identity Reply, if any.
/// </summary>
public static class SysexMessageAnalyzer
{
    public static SysexAnalysis Analyze(IReadOnlyList<byte> stream)
    {
        IReadOnlyList<byte[]> messages = SysexStreamSplitter.Split(stream);
        List<SysexMessageAnalysis> analyses = messages.Select(AnalyzeMessage).ToList();
        return new SysexAnalysis(analyses, stream.Count);
    }

    public static SysexMessageAnalysis AnalyzeMessage(byte[] message)
    {
        bool isComplete = message.Length > 1 && message[^1] == MidiBytes.SysexEnd;
        return new SysexMessageAnalysis(
            message.Length,
            isComplete,
            ManufacturerId.Read(message, MidiBytes.ManufacturerIdIndex),
            RolandChecksum.Verify(message),
            IdentityReply.Parse(message));
    }
}
