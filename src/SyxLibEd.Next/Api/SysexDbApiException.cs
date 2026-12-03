namespace SyxLibEd.Next.Api;

/// <summary>
/// The site answered with an error. The message is the one to show to the user
/// (usually the "detail" field of the Problem Details).
/// </summary>
public sealed class SysexDbApiException : Exception
{
    public SysexDbApiException(string message)
        : base(message)
    {
    }
}
