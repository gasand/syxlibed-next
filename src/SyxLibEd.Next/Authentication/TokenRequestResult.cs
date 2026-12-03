namespace SyxLibEd.Next.Authentication;

/// <summary>
/// Outcome of a request to /connect/token: the tokens, or the OAuth error code.
/// During the device flow an error such as "authorization_pending" is normal, not an exception.
/// </summary>
public sealed record TokenRequestResult(TokenResponse? Tokens, OAuthErrorResponse? Error);
