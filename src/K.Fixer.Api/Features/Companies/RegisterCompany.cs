using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Api.Common.Handlers;
using K.Fixer.Domain.Companies;
using K.Fixer.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;

namespace K.Fixer.Api.Features.Companies;

public static class RegisterCompany
{
    // POST /api/v1/companies
    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapPost(ApiEndpoints.Companies.Register, Endpoint)
            .WithName("Register company")
            .WithSummary("Register a company")
            .WithDescription(
                "The company starts active. Name and tax ID must not be used by another company (409)."
            )
            .ProducesStandardErrors()
            .ProducesConflict();

    private static async Task<Created<CompanyResponse>> Endpoint(
        CompanyRequest request,
        Handler handler,
        CancellationToken ct
    )
    {
        var company = await handler.Handle(request, ct);
        return TypedResults.Created(ApiEndpoints.Companies.ById(company.CompanyId), company);
    }

    internal sealed class Handler(AppDbContext db, TimeProvider clock) : IHandler
    {
        public async Task<CompanyResponse> Handle(CompanyRequest request, CancellationToken ct)
        {
            var details = request.ToDetails();
            await db.EnsureUniqueAsync(details, exceptCompanyId: null, ct);

            var company = Company.Register(details, clock.GetUtcNow());
            db.Companies.Add(company);
            await db.SaveChangesAsync(ct);

            return CompanyResponse.From(company);
        }
    }
}
