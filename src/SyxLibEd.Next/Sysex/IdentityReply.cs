namespace SyxLibEd.Next.Sysex;

/// <summary>
/// Reply to an Identity Request:
/// F0 7E [channel] 06 02 [manufacturer, 1 or 3 bytes] [family, 2 bytes] [member, 2 bytes] [version, 4 bytes] F7.
/// Family and member have the least significant byte first.
/// </summary>
public sealed record IdentityReply(
    byte Channel,
    ManufacturerId Manufacturer,
    int FamilyCode,
    int MemberCode,
    IReadOnlyList<byte> Version)
{
    private const int ChannelIndex = 2;
    private const int SubIdIndex = 3;
    private const int SecondSubIdIndex = 4;
    private const int ManufacturerIndex = 5;
    private const int FamilyLength = 2;
    private const int MemberLength = 2;
    private const int VersionLength = 4;
    private const int EndLength = 1;
    private const int BitsPerDataByte = 7;

    /// <returns>The reply that was read, or null if the message is not an Identity Reply.</returns>
    public static IdentityReply? Parse(IReadOnlyList<byte> message)
    {
        if (!HasIdentityReplyHeader(message))
        {
            return null;
        }

        ManufacturerId? manufacturer = ManufacturerId.Read(message, ManufacturerIndex);
        if (manufacturer is null)
        {
            return null;
        }

        int familyIndex = ManufacturerIndex + manufacturer.Bytes.Count;
        int memberIndex = familyIndex + FamilyLength;
        int versionIndex = memberIndex + MemberLength;
        int expectedLength = versionIndex + VersionLength + EndLength;
        if (message.Count != expectedLength || message[^1] != MidiBytes.SysexEnd)
        {
            return null;
        }

        return new IdentityReply(
            message[ChannelIndex],
            manufacturer,
            ReadLeastSignificantFirst(message, familyIndex),
            ReadLeastSignificantFirst(message, memberIndex),
            message.Skip(versionIndex).Take(VersionLength).ToArray());
    }

    public string ToDisplayText()
    {
        string version = string.Join(" ", Version.Select(HexFormatter.FormatByte));
        return $"Identity Reply: channel {HexFormatter.FormatByte(Channel)}, manufacturer {Manufacturer.ToDisplayText()}, "
            + $"family {FamilyCode:X4}, member {MemberCode:X4}, version {version}";
    }

    private static bool HasIdentityReplyHeader(IReadOnlyList<byte> message)
    {
        return message.Count > ManufacturerIndex
            && message[0] == MidiBytes.SysexStart
            && message[MidiBytes.ManufacturerIdIndex] == MidiBytes.UniversalNonRealTime
            && message[SubIdIndex] == MidiBytes.GeneralInformation
            && message[SecondSubIdIndex] == MidiBytes.IdentityReplySubId;
    }

    /// <summary>
    /// Two 7-bit bytes, least significant first: the bytes 13 01 are worth 13 + 01 * 128 = 0x0093.
    /// </summary>
    private static int ReadLeastSignificantFirst(IReadOnlyList<byte> message, int index)
    {
        return message[index] | (message[index + 1] << BitsPerDataByte);
    }
}
