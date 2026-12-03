using SyxLibEd.Next.Sysex;

namespace SyxLibEd.Next.Tests.Sysex;

public class SysexMessageAnalyzerTests
{
    [Fact]
    public void Analyze_DescribesEachMessage()
    {
        byte[] stream =
        {
            0xF0, 0x41, 0x00, 0x14, 0x12, 0x00, 0x00, 0x00, 0x01, 0x7F, 0xF7,
            0xF0, 0x7E, 0x10, 0x06, 0x02, 0x41, 0x0B, 0x01, 0x03, 0x00, 0x00, 0x01, 0x02, 0x03, 0xF7,
            0xF0, 0x43, 0x10,
        };

        SysexAnalysis analysis = SysexMessageAnalyzer.Analyze(stream);

        Assert.Equal(3, analysis.Messages.Count);
        Assert.Equal(11, analysis.Messages[0].Length);
        Assert.Equal(ChecksumStatus.Valid, analysis.Messages[0].RolandChecksumStatus);
        Assert.NotNull(analysis.Messages[1].IdentityReply);
        Assert.False(analysis.Messages[2].IsComplete);
        Assert.Equal("43", analysis.Messages[2].Manufacturer?.ToString());
        Assert.Equal(0, analysis.BytesOutsideMessages);
    }

    [Fact]
    public void Analyze_CountsBytesOutsideMessages()
    {
        byte[] stream = { 0x01, 0x02, 0xF0, 0x43, 0xF7, 0x03 };

        SysexAnalysis analysis = SysexMessageAnalyzer.Analyze(stream);

        Assert.Single(analysis.Messages);
        Assert.Equal(3, analysis.BytesOutsideMessages);
    }

    [Fact]
    public void Report_ListsTotalsAndMessages()
    {
        byte[] stream = { 0xF0, 0x41, 0x00, 0x14, 0x12, 0x00, 0x00, 0x00, 0x01, 0x7E, 0xF7, 0xF0, 0x43, 0x10 };

        string report = SysexAnalysisReport.Write(SysexMessageAnalyzer.Analyze(stream));

        string[] lines = report.Split("\r\n");
        Assert.Equal("2 message(s), 14 byte(s)", lines[0]);
        Assert.Equal("#1: 11 bytes, manufacturer 41 (Roland), Roland checksum invalid", lines[1]);
        Assert.Equal("#2: 3 bytes, manufacturer 43 (Yamaha), incomplete (no F7)", lines[2]);
    }

    [Theory]
    [InlineData(new byte[] { 0xF0, 0x43, 0xF7 }, null)]
    [InlineData(new byte[] { }, "The outgoing message is empty.")]
    [InlineData(new byte[] { 0x43, 0xF7 }, "The outgoing message must start with F0.")]
    [InlineData(new byte[] { 0xF0, 0x43 }, "The outgoing message must end with F7.")]
    public void OutgoingValidator_RequiresF0AtTheStartAndF7AtTheEnd(byte[] bytes, string? expectedProblem)
    {
        Assert.Equal(expectedProblem, OutgoingSysexValidator.FindProblem(bytes));
    }
}
