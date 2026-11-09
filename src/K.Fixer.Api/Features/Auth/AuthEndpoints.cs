using K.Fixer.Api.Common.Endpoints;

namespace K.Fixer.Api.Features.Auth;

internal sealed class AuthEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("").WithTags(ApiTags.Auth);

        Login.Map(group);
        GetCurrentUser.Map(group);
        ListDemoAccounts.Map(group);
        DemoLogin.Map(group);
    }
}
