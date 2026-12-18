using System.ComponentModel;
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
        [AsParameters] PageQuery page,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var pattern = Search.ContainsPattern(search);

        var result = await db
            .Companies.WhereIf(pattern is not null, c =>
                EF.Functions.ILike(c.Name, pattern!) || EF.Functions.ILike(c.TaxId, pattern!)
            )
            .WhereIf(active is not null, c => c.IsActive == active)
            .OrderBy(c => c.Name)
            .ThenBy(c => c.Id)
            .Select(CompanyResponse.Projection)
            .ToPageAsync(page, ct);

        return TypedResults.Ok(result);
    }
}
