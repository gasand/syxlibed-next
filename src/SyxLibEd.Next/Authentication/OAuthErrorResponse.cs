namespace SyxLibEd.Next.Authentication;

/// <summary>
/// Error response of the OAuth endpoints (RFC 6749 section 5.2), for example "authorization_pending".
/// Error can be missing if the response was not really an OAuth error.
/// </summary>
public sealed record OAuthErrorResponse(string? Error, string? ErrorDescription);
