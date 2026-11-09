using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Api.Common.Paging;
using K.Fixer.Api.Common.Persistence;
using K.Fixer.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Features.Buildings;

public static class GetBuildings
{
    private const string Description =
        "Ordered by name. The search matches the name or the address, case-insensitively.";

    // GET /api/v1/companies/{companyId}/buildings
    internal static void MapForPlatform(RouteGroupBuilder group) =>
        group
            .MapGet(ApiEndpoints.Companies.Buildings, PlatformEndpoint)
            .WithName("Get company buildings")
            .WithSummary("Get a page of a company's buildings")
            .WithDescription(Description)
            .ProducesStandardErrors();

    // GET /api/v1/my-company/buildings
    internal static void MapForCompanyAdmin(RouteGroupBuilder group) =>
        group
            .MapGet(ApiEndpoints.MyCompany.Buildings, CompanyAdminEndpoint)
            .WithName("Get my company buildings")
            .WithSummary("Get a page of my company's buildings")
            .WithDescription(Description)
            .ProducesStandardErrors();

    private static async Task<
        Results<Ok<PageResponse<BuildingResponse>>, NotFound>
    > PlatformEndpoint(
        Guid companyId,
        [Description("Part of the name or address.")] string? search,
        [Description(PageQuery.PageDescription), Range(1, PageQuery.MaxPage)] int? page,
        [Description(PageQuery.PageSizeDescription), Range(1, PageQuery.MaxPageSize)] int? pageSize,
        AppDbContext db,
        CancellationToken ct
    ) =>
        await db.FindCompanyIdAsync(companyId, ct) is { } id
            ? TypedResults.Ok(await Page(db, id, search, PageQuery.Of(page, pageSize), ct))
            : TypedResults.NotFound();

    private static async Task<Ok<PageResponse<BuildingResponse>>> CompanyAdminEndpoint(
        [Description("Part of the name or address.")] string? search,
        [Description(PageQuery.PageDescription), Range(1, PageQuery.MaxPage)] int? page,
        [Description(PageQuery.PageSizeDescription), Range(1, PageQuery.MaxPageSize)] int? pageSize,
        CurrentUser user,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var actor = await db.GetActorAsync(user, ct);
        return TypedResults.Ok(
            await Page(db, actor.CompanyId, search, PageQuery.Of(page, pageSize), ct)
        );
    }

    private static Task<PageResponse<BuildingResponse>> Page(
        AppDbContext db,
        long companyId,
        string? search,
        PageQuery page,
        CancellationToken ct
    )
    {
        var query = db.Buildings.AsNoTracking().Where(b => b.CompanyId == companyId);

        if (Search.ContainsPattern(search) is { } pattern)
            query = query.Where(b =>
                EF.Functions.ILike(b.Name, pattern) || EF.Functions.ILike(b.Address, pattern)
            );

        return query
            .OrderBy(b => b.Name)
            .ThenBy(b => b.Id)
            .Select(BuildingResponse.Projection)
            .ToPageAsync(page, ct);
    }
}
