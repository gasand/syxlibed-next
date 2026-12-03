using SyxLibEd.Next.Sysex;

namespace SyxLibEd.Next.Tests.Sysex;

public class SysexStreamSplitterTests
{
    [Fact]
    public void Split_ReturnsEachF0ToF7Message()
    {
        byte[] stream = { 0xF0, 0x41, 0x10, 0xF7, 0xF0, 0x43, 0xF7 };

        IReadOnlyList<byte[]> messages = SysexStreamSplitter.Split(stream);

        Assert.Equal(2, messages.Count);
        Assert.Equal(new byte[] { 0xF0, 0x41, 0x10, 0xF7 }, messages[0]);
        Assert.Equal(new byte[] { 0xF0, 0x43, 0xF7 }, messages[1]);
    }

    [Fact]
    public void Split_IgnoresBytesOutsideMessages()
    {
        byte[] stream = { 0x00, 0x90, 0xF0, 0x41, 0xF7, 0x12, 0x34 };

        IReadOnlyList<byte[]> messages = SysexStreamSplitter.Split(stream);

        Assert.Single(messages);
        Assert.Equal(new byte[] { 0xF0, 0x41, 0xF7 }, messages[0]);
    }

    [Fact]
    public void Split_KeepsAMessageInterruptedByANewF0()
    {
        byte[] stream = { 0xF0, 0x41, 0x10, 0xF0, 0x43, 0xF7 };

        IReadOnlyList<byte[]> messages = SysexStreamSplitter.Split(stream);

        Assert.Equal(2, messages.Count);
        Assert.Equal(new byte[] { 0xF0, 0x41, 0x10 }, messages[0]);
    }

    [Fact]
    public void Split_KeepsAMessageWithoutEndAtTheEndOfTheStream()
    {
        byte[] stream = { 0xF0, 0x41, 0x10 };

        IReadOnlyList<byte[]> messages = SysexStreamSplitter.Split(stream);

        Assert.Single(messages);
        Assert.Equal(stream, messages[0]);
    }

    [Fact]
    public void Split_OfAnEmptyStream_FindsNoMessages()
    {
        Assert.Empty(SysexStreamSplitter.Split(Array.Empty<byte>()));
    }
}
