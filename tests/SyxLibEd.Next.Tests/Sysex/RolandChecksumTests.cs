using SyxLibEd.Next.Sysex;

namespace SyxLibEd.Next.Tests.Sysex;

public class RolandChecksumTests
{
    [Fact]
    public void DataSetWithOneByteModelId_AndCorrectChecksum_IsValid()
    {
        // D-50: address 00 00 00, data 01, checksum 7F (1 + 7F = 80).
        byte[] message = { 0xF0, 0x41, 0x00, 0x14, 0x12, 0x00, 0x00, 0x00, 0x01, 0x7F, 0xF7 };

        Assert.Equal(ChecksumStatus.Valid, RolandChecksum.Verify(message));
    }

    [Fact]
    public void DataSetWithWrongChecksum_IsInvalid()
    {
        byte[] message = { 0xF0, 0x41, 0x00, 0x14, 0x12, 0x00, 0x00, 0x00, 0x01, 0x7E, 0xF7 };

        Assert.Equal(ChecksumStatus.Invalid, RolandChecksum.Verify(message));
    }

    [Fact]
    public void DataSetWithThreeByteModelId_IsChecked()
    {
        // Model ID 00 00 3B: command 12 is at the seventh byte.
        byte[] message = { 0xF0, 0x41, 0x10, 0x00, 0x00, 0x3B, 0x12, 0x01, 0x00, 0x00, 0x00, 0x05, 0x7A, 0xF7 };

        Assert.Equal(ChecksumStatus.Valid, RolandChecksum.Verify(message));
    }

    [Fact]
    public void RequestCommand_IsChecked()
    {
        byte[] message = { 0xF0, 0x41, 0x10, 0x16, 0x11, 0x00, 0x00, 0x00, 0x00, 0x00, 0x01, 0x7F, 0xF7 };

        Assert.Equal(ChecksumStatus.Valid, RolandChecksum.Verify(message));
    }

    [Fact]
    public void HistoricalRolandLayout_IsNotChecked()
    {
        // Alpha Juno: F0 41 35 [channel] 23 ... without a checksum.
        byte[] message = { 0xF0, 0x41, 0x35, 0x00, 0x23, 0x20, 0x01, 0x10, 0xF7 };

        Assert.Equal(ChecksumStatus.NotChecked, RolandChecksum.Verify(message));
    }

    [Fact]
    public void OtherManufacturers_AreNotChecked()
    {
        byte[] message = { 0xF0, 0x43, 0x00, 0x14, 0x12, 0x00, 0x00, 0x00, 0x01, 0x7E, 0xF7 };

        Assert.Equal(ChecksumStatus.NotChecked, RolandChecksum.Verify(message));
    }

    [Fact]
    public void OtherRolandCommands_AreNotChecked()
    {
        byte[] message = { 0xF0, 0x41, 0x10, 0x16, 0x40, 0x00, 0x00, 0x01, 0x7E, 0xF7 };

        Assert.Equal(ChecksumStatus.NotChecked, RolandChecksum.Verify(message));
    }

    [Fact]
    public void IncompleteMessage_IsNotChecked()
    {
        byte[] message = { 0xF0, 0x41, 0x00, 0x14, 0x12, 0x00, 0x00, 0x00, 0x01, 0x7F };

        Assert.Equal(ChecksumStatus.NotChecked, RolandChecksum.Verify(message));
    }
}
