using SyxLibEd.Next.Sysex;

namespace SyxLibEd.Next.Tests.Sysex;

public class HexFormatterTests
{
    [Fact]
    public void Format_SeparatesBytesWithSpacesInUpperCase()
    {
        string text = HexFormatter.Format(new byte[] { 0xF0, 0x43, 0x0a, 0xF7 });

        Assert.Equal("F0 43 0A F7", text);
    }

    [Fact]
    public void Format_StartsEachMessageOnANewLine()
    {
        string text = HexFormatter.Format(new byte[] { 0xF0, 0x41, 0xF7, 0xF0, 0x42, 0xF7 });

        Assert.Equal("F0 41 F7\r\nF0 42 F7", text);
    }

    [Fact]
    public void Format_OfNoBytes_IsEmpty()
    {
        Assert.Equal(string.Empty, HexFormatter.Format(Array.Empty<byte>()));
    }

    [Fact]
    public void FormattedText_ParsesBackToTheSameBytes()
    {
        byte[] bytes = { 0xF0, 0x7E, 0x7F, 0x06, 0x01, 0xF7, 0xF0, 0x43, 0xF7 };

        HexParseResult result = HexParser.Parse(HexFormatter.Format(bytes));

        Assert.Equal(bytes, result.Bytes);
    }
}
