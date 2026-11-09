using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Features.Companies;

public static class GetCompany
{
    // GET /api/v1/companies/{companyId}
    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapGet(ApiEndpoints.Companies.Get, Endpoint)
            .WithName("Get company")
            .WithSummary("Get a company")
            .ProducesStandardErrors();

    private static async Task<Results<Ok<CompanyResponse>, NotFound>> Endpoint(
        Guid companyId,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var company = await db
            .Companies.AsNoTracking()
            .Where(c => c.Gid == companyId)
            .Select(CompanyResponse.Projection)
            .SingleOrDefaultAsync(ct);

        return company is null ? TypedResults.NotFound() : TypedResults.Ok(company);
    }
}
