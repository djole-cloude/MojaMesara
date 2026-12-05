namespace MojaMesara.Contracts.Common;

/// <summary>The one paging request shape: a 1-based page number and a page size.</summary>
public sealed record PageRequest(int Page, int PageSize)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    /// <summary>Rows to skip before this page.</summary>
    public int Skip => (Page - 1) * PageSize;
}
