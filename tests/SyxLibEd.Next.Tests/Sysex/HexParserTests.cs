using SyxLibEd.Next.Sysex;

namespace SyxLibEd.Next.Tests.Sysex;

public class HexParserTests
{
    [Fact]
    public void Parse_ReadsPairsSeparatedBySpacesTabsAndLineBreaks()
    {
        HexParseResult result = HexParser.Parse(" f0 43\t10\r\n7f  F7 ");

        Assert.True(result.IsValid);
        Assert.Equal(new byte[] { 0xF0, 0x43, 0x10, 0x7F, 0xF7 }, result.Bytes);
    }

    [Fact]
    public void Parse_OfBlankText_GivesNoBytes()
    {
        HexParseResult result = HexParser.Parse("   \r\n");

        Assert.True(result.IsValid);
        Assert.Empty(result.Bytes);
    }

    [Theory]
    [InlineData("F0 4 F7")]
    [InlineData("F0 431 F7")]
    [InlineData("F0 G1 F7")]
    [InlineData("F043F7")]
    [InlineData("0xF0")]
    public void Parse_RejectsAnythingThatIsNotAHexPair(string text)
    {
        HexParseResult result = HexParser.Parse(text);

        Assert.False(result.IsValid);
        Assert.Empty(result.Bytes);
        Assert.NotNull(result.ErrorMessage);
    }
}
