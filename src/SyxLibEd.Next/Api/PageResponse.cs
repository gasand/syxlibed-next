namespace SyxLibEd.Next.Api;

/// <summary>
/// One page of an API list. TotalCount counts the items of all the pages.
/// </summary>
public sealed record PageResponse<TItem>(IReadOnlyList<TItem> Items, int Page, int PageSize, int TotalCount);
