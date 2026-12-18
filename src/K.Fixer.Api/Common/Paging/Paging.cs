using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Common.Paging;

/// <summary>Page of a list, from the query string (?page=2&amp;pageSize=50): an [AsParameters] parameter of the endpoint.</summary>
public sealed record PageQuery(
    [FromQuery(Name = "page")]
    [Description("1-based page number; 1 when left out.")]
    [Range(1, 100_000)]
        int Page = 1,
    [FromQuery(Name = "pageSize")]
    [Description("Items per page, 1 to 100; 20 when left out.")]
    [Range(1, 100)]
        int PageSize = 20
)
{
    internal int Skip => (Page - 1) * PageSize;
}

public sealed record PageResponse<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}

internal static class PagingExtensions
{
    extension<T>(IQueryable<T> query)
    {
        /// <summary>Count and page in the database. The query must already be ordered.</summary>
        public async Task<PageResponse<T>> ToPageAsync(PageQuery page, CancellationToken ct)
        {
            var total = await query.CountAsync(ct);
            var items = await query.Skip(page.Skip).Take(page.PageSize).ToListAsync(ct);
            return new PageResponse<T>(items, total, page.Page, page.PageSize);
        }
    }
}
