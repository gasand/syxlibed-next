namespace SyxLibEd.Next.Sysex;

/// <summary>
/// Outcome of reading hexadecimal text: the bytes that were read, or the reason why the text is not valid.
/// </summary>
public sealed record HexParseResult(byte[] Bytes, string? ErrorMessage)
{
    public bool IsValid => ErrorMessage is null;

    public static HexParseResult Success(byte[] bytes)
    {
        return new HexParseResult(bytes, null);
    }

    public static HexParseResult Failure(string errorMessage)
    {
        return new HexParseResult([], errorMessage);
    }
}
