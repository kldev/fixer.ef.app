using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Common.Paging;

/// <summary>
/// Page of a list, from the query string (?page=2&amp;pageSize=50). Endpoints take <c>page</c> and <c>pageSize</c>
/// as two plain parameters with the attributes below - not [AsParameters] PageQuery: Microsoft.AspNetCore.OpenApi 10
/// throws InvalidCastException generating the document for validation attributes on an [AsParameters] type.
/// </summary>
internal sealed record PageQuery(int Page, int PageSize)
{
    public const int MaxPage = 100_000;
    public const int MaxPageSize = 100;
    private const int DefaultPageSize = 20;
    public const string PageDescription = "1-based page number; 1 when left out.";
    public const string PageSizeDescription = "Items per page, 1 to 100; 20 when left out.";

    public int Skip => (Page - 1) * PageSize;

    public static PageQuery Of(int? page, int? pageSize) =>
        new(page ?? 1, pageSize ?? DefaultPageSize);
}

public sealed record PageResponse<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}

internal static class PagingExtensions
{
    /// <summary>Count and page in the database. The query must already be ordered.</summary>
    public static async Task<PageResponse<T>> ToPageAsync<T>(
        this IQueryable<T> query,
        PageQuery page,
        CancellationToken ct
    )
    {
        var total = await query.CountAsync(ct);
        var items = await query.Skip(page.Skip).Take(page.PageSize).ToListAsync(ct);
        return new PageResponse<T>(items, total, page.Page, page.PageSize);
    }
}
