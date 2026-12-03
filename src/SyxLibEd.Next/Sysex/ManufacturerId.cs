namespace SyxLibEd.Next.Sysex;

/// <summary>
/// MIDI Manufacturer ID: one byte (43 Yamaha), or three bytes when the first is 00 (00 20 29 Novation).
/// </summary>
public sealed class ManufacturerId
{
    private const int ExtendedLength = 3;
    private const byte RolandId = 0x41;

    /// <summary>
    /// Only the most common names, to give an idea at a glance; the complete list with the names
    /// is in the SysexDB catalog (GET /api/v1/manufacturers).
    /// </summary>
    private static readonly Dictionary<string, string> WellKnownNames = new()
    {
        ["01"] = "Sequential",
        ["40"] = "Kawai",
        ["41"] = "Roland",
        ["42"] = "Korg",
        ["43"] = "Yamaha",
        ["44"] = "Casio",
        ["47"] = "Akai",
        ["7D"] = "Non-commercial",
        ["7E"] = "Universal Non-Real Time",
        ["7F"] = "Universal Real Time",
    };

    private ManufacturerId(byte[] bytes)
    {
        Bytes = bytes;
    }

    public IReadOnlyList<byte> Bytes { get; }

    public bool IsRoland => Bytes.Count == 1 && Bytes[0] == RolandId;

    public string? WellKnownName => WellKnownNames.GetValueOrDefault(ToString());

    /// <summary>
    /// Reads the Manufacturer ID that starts at the given position (1 in a normal message,
    /// further on inside an Identity Reply). Null if the bytes are missing or are not data bytes.
    /// </summary>
    public static ManufacturerId? Read(IReadOnlyList<byte> message, int startIndex)
    {
        if (startIndex >= message.Count || !MidiBytes.IsDataByte(message[startIndex]))
        {
            return null;
        }

        bool isExtended = message[startIndex] == MidiBytes.ExtendedManufacturerIdPrefix;
        int length = isExtended ? ExtendedLength : 1;
        if (startIndex + length > message.Count)
        {
            return null;
        }

        byte[] bytes = message.Skip(startIndex).Take(length).ToArray();
        return bytes.All(MidiBytes.IsDataByte) ? new ManufacturerId(bytes) : null;
    }

    public string ToDisplayText()
    {
        string? name = WellKnownName;
        return name is null ? ToString() : $"{this} ({name})";
    }

    public override string ToString()
    {
        return string.Join(" ", Bytes.Select(HexFormatter.FormatByte));
    }
}
