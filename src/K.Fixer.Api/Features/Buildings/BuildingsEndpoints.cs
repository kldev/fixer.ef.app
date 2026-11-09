using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Endpoints;

namespace K.Fixer.Api.Features.Buildings;

/// <summary>
/// The same three operations for two audiences: the platform admin names the company in the route,
/// the company admin works on the company from the token.
/// </summary>
internal sealed class BuildingsEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var platform = app.MapGroup("")
            .WithTags(ApiTags.PlatformBuildings)
            .RequireAuthorization(Policies.Admin);
        GetBuildings.MapForPlatform(platform);
        RegisterBuilding.MapForPlatform(platform);
        UpdateBuilding.MapForPlatform(platform);

        var company = app.MapGroup("")
            .WithTags(ApiTags.CompanyBuildings)
            .RequireAuthorization(Policies.CompanyAdmin);
        GetBuildings.MapForCompanyAdmin(company);
        RegisterBuilding.MapForCompanyAdmin(company);
        UpdateBuilding.MapForCompanyAdmin(company);
    }
}
