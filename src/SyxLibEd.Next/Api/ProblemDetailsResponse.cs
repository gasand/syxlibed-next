namespace SyxLibEd.Next.Api;

/// <summary>
/// Body of the API error responses (RFC 9457, application/problem+json).
/// </summary>
public sealed record ProblemDetailsResponse(string? Title, string? Detail, int? Status);
