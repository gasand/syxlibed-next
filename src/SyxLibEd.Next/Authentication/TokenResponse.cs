namespace SyxLibEd.Next.Authentication;

/// <summary>
/// Successful response of POST /connect/token.
/// </summary>
/// <param name="ExpiresIn">Seconds the access token stays valid.</param>
public sealed record TokenResponse(string AccessToken, string? RefreshToken, int ExpiresIn);
