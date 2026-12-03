namespace SyxLibEd.Next.Authentication;

/// <summary>
/// Response of POST /connect/device (RFC 8628). The JSON names are in snake_case, as OAuth requires.
/// </summary>
/// <param name="ExpiresIn">Seconds the code stays valid.</param>
/// <param name="Interval">Minimum seconds between two attempts on /connect/token.</param>
public sealed record DeviceAuthorizationResponse(
    string DeviceCode,
    string UserCode,
    string VerificationUri,
    string? VerificationUriComplete,
    int ExpiresIn,
    int? Interval);
