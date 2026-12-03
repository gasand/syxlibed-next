using System.Globalization;
using System.Text;

namespace SyxLibEd.Next.Sysex;

/// <summary>
/// Writes bytes as hexadecimal text for the panes: "F0 43 10 ... F7".
/// </summary>
public static class HexFormatter
{
    private const string ByteSeparator = " ";

    /// <summary>Windows TextBoxes break lines only on CR LF.</summary>
    public const string LineBreak = "\r\n";

    private const int CharactersPerByte = 3;

    /// <summary>
    /// A line break follows every F7, so each message of a file with several messages starts on
    /// its own line and it is easy to see where one ends and the next begins.
    /// </summary>
    public static string Format(IReadOnlyList<byte> bytes)
    {
        var text = new StringBuilder(bytes.Count * CharactersPerByte);
        for (int index = 0; index < bytes.Count; index++)
        {
            bool isFirstByte = index == 0;
            if (!isFirstByte)
            {
                text.Append(bytes[index - 1] == MidiBytes.SysexEnd ? LineBreak : ByteSeparator);
            }

            text.Append(FormatByte(bytes[index]));
        }

        return text.ToString();
    }

    public static string FormatByte(byte value)
    {
        return value.ToString("X2", CultureInfo.InvariantCulture);
    }
}
