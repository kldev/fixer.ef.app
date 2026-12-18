using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Errors;
using K.Fixer.Api.Common.Handlers;
using K.Fixer.Domain.Users;
using K.Fixer.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace K.Fixer.Api.Features.Auth;

public static class DemoLogin
{
    public sealed record Request(
        [property: Description("The role to sign in as; the API picks its demo account.")]
        [Required]
            UserRole? Role
    );

    // POST /api/v1/auth/demo-login - signs in as a role's demo account without a password.
    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapPost(ApiEndpoints.Auth.DemoLogin, Endpoint)
            .AllowAnonymous()
            .WithName("Demo login")
            .WithSummary("Sign in as the demo account of a role")
            .WithDescription(
                "No password: only with DemoSignIn:Enabled (development, showcase), otherwise 404. The same token as "
                    + "POST /auth/login, for the account GET /auth/demo-accounts lists for that role."
            )
            .ProducesValidationProblem();

    private static async Task<Results<Ok<Login.Response>, ProblemHttpResult>> Endpoint(
        Request request,
        IOptions<DemoSignInOptions> options,
        Handler handler,
        CancellationToken ct
    )
    {
        if (!options.Value.Enabled)
            return DemoAccounts.Disabled();

        return await handler.Handle(request.Role!.Value, ct) is { } response
            ? TypedResults.Ok(response)
            : ApiProblem.Of(
                StatusCodes.Status404NotFound,
                "auth.demo-account-missing",
                $"There is no active demo account for the role {request.Role}."
            );
    }

    internal sealed class Handler(AppDbContext db, AccessTokenIssuer tokens) : IHandler
    {
        public async Task<Login.Response?> Handle(UserRole role, CancellationToken ct) =>
            await db.FindDemoAccountAsync(role, ct) is { } account
                ? Login.Response.For(account.User, tokens.Issue(account.User))
                : null;
    }
}
