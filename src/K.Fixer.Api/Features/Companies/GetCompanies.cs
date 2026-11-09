using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Api.Common.Paging;
using K.Fixer.Api.Common.Persistence;
using K.Fixer.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Features.Companies;

public static class GetCompanies
{
    // GET /api/v1/companies - every company, searchable.
    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapGet(ApiEndpoints.Companies.List, Endpoint)
            .WithName("Get companies")
            .WithSummary("Get a page of companies")
            .WithDescription(
                "Ordered by name. The search matches the name or the tax ID, case-insensitively."
            )
            .ProducesStandardErrors();

    private static async Task<Ok<PageResponse<CompanyResponse>>> Endpoint(
        [Description("Part of the name or tax ID.")] string? search,
        [Description("true: only active companies; false: only deactivated ones.")] bool? active,
        [Description(PageQuery.PageDescription), Range(1, PageQuery.MaxPage)] int? page,
        [Description(PageQuery.PageSizeDescription), Range(1, PageQuery.MaxPageSize)] int? pageSize,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var query = db.Companies.AsNoTracking();

        if (Search.ContainsPattern(search) is { } pattern)
            query = query.Where(c =>
                EF.Functions.ILike(c.Name, pattern) || EF.Functions.ILike(c.TaxId, pattern)
            );

        if (active is { } isActive)
            query = query.Where(c => c.IsActive == isActive);

        var result = await query
            .OrderBy(c => c.Name)
            .ThenBy(c => c.Id)
            .Select(CompanyResponse.Projection)
            .ToPageAsync(PageQuery.Of(page, pageSize), ct);

        return TypedResults.Ok(result);
    }
}
