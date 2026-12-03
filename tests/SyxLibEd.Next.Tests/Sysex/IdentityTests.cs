using SyxLibEd.Next.Sysex;

namespace SyxLibEd.Next.Tests.Sysex;

public class IdentityTests
{
    [Fact]
    public void IdentityRequest_IsTheUniversalRequestForAllDevices()
    {
        Assert.Equal(new byte[] { 0xF0, 0x7E, 0x7F, 0x06, 0x01, 0xF7 }, IdentityRequest.CreateMessage());
    }

    [Fact]
    public void IdentityReply_WithOneByteManufacturer_IsParsed()
    {
        byte[] reply = { 0xF0, 0x7E, 0x10, 0x06, 0x02, 0x41, 0x0B, 0x01, 0x03, 0x00, 0x00, 0x01, 0x02, 0x03, 0xF7 };

        IdentityReply? identity = IdentityReply.Parse(reply);

        Assert.NotNull(identity);
        Assert.Equal(0x10, identity.Channel);
        Assert.True(identity.Manufacturer.IsRoland);
        Assert.Equal(0x0B + (0x01 << 7), identity.FamilyCode);
        Assert.Equal(0x0003, identity.MemberCode);
        Assert.Equal(new byte[] { 0x00, 0x01, 0x02, 0x03 }, identity.Version);
    }

    [Fact]
    public void IdentityReply_WithThreeByteManufacturer_IsParsed()
    {
        byte[] reply = { 0xF0, 0x7E, 0x7F, 0x06, 0x02, 0x00, 0x20, 0x29, 0x48, 0x01, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0xF7 };

        IdentityReply? identity = IdentityReply.Parse(reply);

        Assert.NotNull(identity);
        Assert.Equal("00 20 29", identity.Manufacturer.ToString());
        Assert.Equal(0x48 + (0x01 << 7), identity.FamilyCode);
        Assert.Equal(0, identity.MemberCode);
    }

    [Fact]
    public void IdentityReply_DisplayTextShowsTheFields()
    {
        byte[] reply = { 0xF0, 0x7E, 0x00, 0x06, 0x02, 0x43, 0x00, 0x41, 0x2E, 0x02, 0x00, 0x00, 0x00, 0x01, 0xF7 };

        IdentityReply? identity = IdentityReply.Parse(reply);

        Assert.NotNull(identity);
        Assert.Equal("Identity Reply: channel 00, manufacturer 43 (Yamaha), family 2080, member 012E, version 00 00 00 01", identity.ToDisplayText());
    }

    [Theory]
    [InlineData(new byte[] { 0xF0, 0x7E, 0x7F, 0x06, 0x01, 0xF7 })]
    [InlineData(new byte[] { 0xF0, 0x7E, 0x10, 0x06, 0x02, 0x41, 0x0B, 0x01, 0x03, 0x00, 0x00, 0x01, 0x02, 0xF7 })]
    [InlineData(new byte[] { 0xF0, 0x41, 0x10, 0x06, 0x02, 0x41, 0x0B, 0x01, 0x03, 0x00, 0x00, 0x01, 0x02, 0x03, 0xF7 })]
    public void IdentityReply_OtherMessagesAreNotReplies(byte[] message)
    {
        Assert.Null(IdentityReply.Parse(message));
    }
}
