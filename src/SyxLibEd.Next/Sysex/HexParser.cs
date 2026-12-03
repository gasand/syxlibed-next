using System.Globalization;

namespace SyxLibEd.Next.Sysex;

/// <summary>
/// Reads the text of the outgoing pane: pairs of hexadecimal digits separated by spaces or line breaks.
/// </summary>
public static class HexParser
{
    private const int HexDigitsPerByte = 2;

    private static readonly char[] ByteSeparators = [' ', '\t', '\r', '\n'];

    public static HexParseResult Parse(string text)
    {
        string[] tokens = text.Split(ByteSeparators, StringSplitOptions.RemoveEmptyEntries);
        var bytes = new List<byte>(tokens.Length);
        foreach (string token in tokens)
        {
            if (!TryParseByte(token, out byte value))
            {
                return HexParseResult.Failure($"\"{token}\" is not a hexadecimal byte: use two digits per byte, e.g. F0 43 10.");
            }

            bytes.Add(value);
        }

        return HexParseResult.Success(bytes.ToArray());
    }

    private static bool TryParseByte(string token, out byte value)
    {
        value = 0;
        if (token.Length != HexDigitsPerByte)
        {
            return false;
        }

        return byte.TryParse(token, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out value);
    }
}
