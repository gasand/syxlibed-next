using SyxLibEd.Next.Sysex;

namespace SyxLibEd.Next.Tests.Sysex;

public class ManufacturerIdTests
{
    [Fact]
    public void Read_OneByteId()
    {
        ManufacturerId? manufacturer = ManufacturerId.Read(new byte[] { 0xF0, 0x43, 0x10, 0xF7 }, 1);

        Assert.NotNull(manufacturer);
        Assert.Equal("43", manufacturer.ToString());
        Assert.Equal("43 (Yamaha)", manufacturer.ToDisplayText());
    }

    [Fact]
    public void Read_ThreeByteIdWhenTheFirstByteIsZero()
    {
        ManufacturerId? manufacturer = ManufacturerId.Read(new byte[] { 0xF0, 0x00, 0x20, 0x29, 0x01, 0xF7 }, 1);

        Assert.NotNull(manufacturer);
        Assert.Equal(new byte[] { 0x00, 0x20, 0x29 }, manufacturer.Bytes);
        Assert.Equal("00 20 29", manufacturer.ToDisplayText());
    }

    [Fact]
    public void Read_RecognisesRoland()
    {
        ManufacturerId? manufacturer = ManufacturerId.Read(new byte[] { 0xF0, 0x41, 0xF7 }, 1);

        Assert.NotNull(manufacturer);
        Assert.True(manufacturer.IsRoland);
    }

    [Fact]
    public void Read_ReturnsNullWhenTheIdIsAStatusByte()
    {
        Assert.Null(ManufacturerId.Read(new byte[] { 0xF0, 0xF7 }, 1));
    }

    [Fact]
    public void Read_ReturnsNullWhenAThreeByteIdIsCutShort()
    {
        Assert.Null(ManufacturerId.Read(new byte[] { 0xF0, 0x00, 0x20 }, 1));
        Assert.Null(ManufacturerId.Read(new byte[] { 0xF0, 0x00, 0x20, 0xF7 }, 1));
    }

    [Fact]
    public void Read_ReturnsNullPastTheEndOfTheMessage()
    {
        Assert.Null(ManufacturerId.Read(new byte[] { 0xF0 }, 1));
    }
}
