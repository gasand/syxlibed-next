namespace SyxLibEd.Next.Sysex;

/// <summary>
/// Fixed values of the MIDI protocol needed to read and write SysEx messages.
/// </summary>
public static class MidiBytes
{
    public const byte SysexStart = 0xF0;
    public const byte SysexEnd = 0xF7;

    /// <summary>From 80 upwards a byte is a status byte; MIDI data uses 7 bits only.</summary>
    public const byte FirstStatusByte = 0x80;

    /// <summary>A Manufacturer ID that starts with 00 is three bytes long.</summary>
    public const byte ExtendedManufacturerIdPrefix = 0x00;

    public const byte UniversalNonRealTime = 0x7E;
    public const byte UniversalRealTime = 0x7F;

    /// <summary>The "all instruments" device ID of universal messages.</summary>
    public const byte AllDevices = 0x7F;

    public const byte GeneralInformation = 0x06;
    public const byte IdentityRequestSubId = 0x01;
    public const byte IdentityReplySubId = 0x02;

    /// <summary>Position of the Manufacturer ID, right after F0.</summary>
    public const int ManufacturerIdIndex = 1;

    public static bool IsDataByte(byte value)
    {
        return value < FirstStatusByte;
    }
}
