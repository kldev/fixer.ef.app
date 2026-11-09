using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Domain.Users;
using Microsoft.AspNetCore.Http.HttpResults;

namespace K.Fixer.Api.Features.Auth;

public static class GetCurrentUser
{
    public sealed record Response(
        Guid UserId,
        UserRole Role,
        string FullName,
        string? Email,
        Guid? CompanyId
    );

    // GET /api/v1/auth/me - who the token belongs to.
    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapGet(ApiEndpoints.Auth.Me, Endpoint)
            .WithName("Get current user")
            .WithSummary("Get the signed-in account")
            .WithDescription("Read from the access token; no database call.")
            .ProducesStandardErrors();

    private static Ok<Response> Endpoint(CurrentUser user) =>
        TypedResults.Ok(
            new Response(user.UserId, user.Role, user.FullName, user.Email, user.CompanyId)
        );
}
