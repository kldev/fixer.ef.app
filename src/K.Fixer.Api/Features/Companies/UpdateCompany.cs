using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Api.Common.Handlers;
using K.Fixer.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Features.Companies;

public static class UpdateCompany
{
    // PUT /api/v1/companies/{companyId}
    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapPut(ApiEndpoints.Companies.Update, Endpoint)
            .WithName("Update company")
            .WithSummary("Change a company's details")
            .WithDescription("Replaces all details; an empty contact e-mail or phone clears it.")
            .ProducesStandardErrors()
            .ProducesConflict();

    private static async Task<Results<Ok<CompanyResponse>, NotFound>> Endpoint(
        Guid companyId,
        CompanyRequest request,
        Handler handler,
        CancellationToken ct
    ) =>
        await handler.Handle(companyId, request, ct) is { } company
            ? TypedResults.Ok(company)
            : TypedResults.NotFound();

    internal sealed class Handler(AppDbContext db, TimeProvider clock) : IHandler
    {
        public async Task<CompanyResponse?> Handle(
            Guid companyId,
            CompanyRequest request,
            CancellationToken ct
        )
        {
            var company = await db.Companies.SingleOrDefaultAsync(c => c.Gid == companyId, ct);
            if (company is null)
                return null;

            var details = request.ToDetails();
            await db.EnsureUniqueAsync(details, company.Id, ct);

            company.ChangeDetails(details, clock.GetUtcNow());
            await db.SaveChangesAsync(ct);

            return CompanyResponse.From(company);
        }
    }
}
