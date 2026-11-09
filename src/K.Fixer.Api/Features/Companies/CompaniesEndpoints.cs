using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Endpoints;

namespace K.Fixer.Api.Features.Companies;

internal sealed class CompaniesEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var platform = app.MapGroup("")
            .WithTags(ApiTags.PlatformCompanies)
            .RequireAuthorization(Policies.Admin);
        GetCompanies.Map(platform);
        GetCompany.Map(platform);
        RegisterCompany.Map(platform);
        UpdateCompany.Map(platform);
        GetTechnicians.MapForPlatform(platform);

        var company = app.MapGroup("")
            .WithTags(ApiTags.CompanyTechnicians)
            .RequireAuthorization(Policies.CompanyAdmin);
        GetTechnicians.MapForCompanyAdmin(company);
    }
}
