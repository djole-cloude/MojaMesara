namespace MojaMesara.Contracts.Common;

/// <summary>The one paged response shape: the rows of one page plus the total number of matching rows.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
