namespace SyxLibEd.Next.Sysex;

/// <summary>
/// Checksum of Roland messages in the modern form (from the D-50 onwards):
/// F0 41 [device] [model] [command 11 or 12] [address and data] [checksum] F7.
/// The sum of address, data and checksum must be a multiple of 128.
/// It is the same rule the site applies, so the analysis here and the one of the API agree.
/// </summary>
public static class RolandChecksum
{
    private const byte RequestCommand = 0x11;
    private const byte DataSetCommand = 0x12;
    private const int OperationOrDeviceIdIndex = 2;
    private const int ModelIdIndex = 3;
    private const int MaximumModelIdLength = 3;
    private const byte ModelIdExtensionByte = 0x00;
    private const int SevenBitModulo = 128;

    /// <summary>
    /// In the older form (JX-8P, Alpha Juno...) the third byte is an operation code between
    /// 30 and 45 instead of a device ID: those messages do not have this checksum.
    /// </summary>
    private const byte FirstHistoricalOperation = 0x30;
    private const byte LastHistoricalOperation = 0x45;

    /// <param name="message">A complete message, from F0 to F7 included.</param>
    public static ChecksumStatus Verify(IReadOnlyList<byte> message)
    {
        if (!HasModernRolandLayout(message))
        {
            return ChecksumStatus.NotChecked;
        }

        int commandIndex = ModelIdIndex + FindModelIdLength(message);
        int firstBodyIndex = commandIndex + 1;
        int endIndex = message.Count - 1;
        bool hasBody = firstBodyIndex < endIndex;
        if (!hasBody || !IsChecksummedCommand(message[commandIndex]))
        {
            return ChecksumStatus.NotChecked;
        }

        int bodyLength = endIndex - firstBodyIndex;
        int sum = message.Skip(firstBodyIndex).Take(bodyLength).Sum(value => value);
        return sum % SevenBitModulo == 0 ? ChecksumStatus.Valid : ChecksumStatus.Invalid;
    }

    private static bool HasModernRolandLayout(IReadOnlyList<byte> message)
    {
        if (message.Count <= ModelIdIndex + 1 || message[^1] != MidiBytes.SysexEnd)
        {
            return false;
        }

        ManufacturerId? manufacturer = ManufacturerId.Read(message, MidiBytes.ManufacturerIdIndex);
        byte operationOrDeviceId = message[OperationOrDeviceIdIndex];
        bool isHistorical = operationOrDeviceId >= FirstHistoricalOperation && operationOrDeviceId <= LastHistoricalOperation;
        return manufacturer is not null && manufacturer.IsRoland && !isHistorical;
    }

    /// <summary>
    /// The Model ID is one byte, extended in recent models by one or two leading 00 (00 00 3B).
    /// </summary>
    private static int FindModelIdLength(IReadOnlyList<byte> message)
    {
        int length = 1;
        while (length < MaximumModelIdLength
            && ModelIdIndex + length < message.Count - 1
            && message[ModelIdIndex + length - 1] == ModelIdExtensionByte)
        {
            length++;
        }

        return length;
    }

    private static bool IsChecksummedCommand(byte command)
    {
        return command == RequestCommand || command == DataSetCommand;
    }
}
