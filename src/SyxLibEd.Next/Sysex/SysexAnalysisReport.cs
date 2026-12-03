using System.Text;

namespace SyxLibEd.Next.Sysex;

/// <summary>
/// Writes the analysis as readable lines of text for the box under the bytes.
/// </summary>
public static class SysexAnalysisReport
{
    private const string DetailIndent = "    ";

    public static string Write(SysexAnalysis analysis)
    {
        var report = new StringBuilder();
        report.Append(DescribeTotals(analysis));
        for (int index = 0; index < analysis.Messages.Count; index++)
        {
            report.Append(HexFormatter.LineBreak);
            report.Append(DescribeMessage(index + 1, analysis.Messages[index]));
        }

        return report.ToString();
    }

    private static string DescribeTotals(SysexAnalysis analysis)
    {
        string totals = $"{analysis.Messages.Count} message(s), {analysis.TotalLength} byte(s)";
        if (analysis.BytesOutsideMessages > 0)
        {
            totals += $", {analysis.BytesOutsideMessages} byte(s) outside F0...F7";
        }

        return totals;
    }

    private static string DescribeMessage(int messageNumber, SysexMessageAnalysis message)
    {
        var parts = new List<string> { $"#{messageNumber}: {message.Length} bytes" };
        parts.Add(message.Manufacturer is null ? "no manufacturer ID" : $"manufacturer {message.Manufacturer.ToDisplayText()}");
        if (!message.IsComplete)
        {
            parts.Add("incomplete (no F7)");
        }

        if (message.RolandChecksumStatus != ChecksumStatus.NotChecked)
        {
            parts.Add($"Roland checksum {message.RolandChecksumStatus.ToString().ToLowerInvariant()}");
        }

        string description = string.Join(", ", parts);
        return message.IdentityReply is null
            ? description
            : description + HexFormatter.LineBreak + DetailIndent + message.IdentityReply.ToDisplayText();
    }
}
