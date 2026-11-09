using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Handlers;
using K.Fixer.Domain.Users;
using K.Fixer.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Features.Auth;

public static class Login
{
    public sealed record Request(
        [property: Description("E-mail of a company user, or the user name of the platform admin.")]
        [Required, MaxLength(100)]
            string Username,
        [property: Description("The account password.")] [Required, MaxLength(200)] string Password
    );

    public sealed record Response(
        string AccessToken,
        DateTimeOffset ExpiresAt,
        Guid UserId,
        UserRole Role,
        string FullName,
        Guid? CompanyId
    );

    // POST /api/v1/auth/login - exchanges credentials for an access token.
    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapPost(ApiEndpoints.Auth.Login, Endpoint)
            .AllowAnonymous()
            .WithName("Login")
            .WithSummary("Sign in and get an access token")
            .WithDescription(
                "An e-mail signs in a company user (company admin, technician, resident); anything else is the platform "
                    + "admin's user name. Wrong user name and wrong password give the same 401. A disabled or locked "
                    + "account gives 403 - only after the password matched."
            )
            .ProducesValidationProblem();

    private static async Task<Results<Ok<Response>, ProblemHttpResult>> Endpoint(
        Request request,
        Handler handler,
        CancellationToken ct
    ) =>
        await handler.Handle(request, ct) switch
        {
            Outcome.Success success => TypedResults.Ok(success.Response),
            Outcome.Disabled => TypedResults.Problem(
                title: "The account is disabled or locked.",
                statusCode: StatusCodes.Status403Forbidden,
                extensions: new Dictionary<string, object?> { ["code"] = "auth.account-disabled" }
            ),
            _ => TypedResults.Problem(
                title: "Invalid user name or password.",
                statusCode: StatusCodes.Status401Unauthorized,
                extensions: new Dictionary<string, object?>
                {
                    ["code"] = "auth.invalid-credentials",
                }
            ),
        };

    internal abstract record Outcome
    {
        public sealed record Success(Response Response) : Outcome;

        public sealed record InvalidCredentials : Outcome;

        public sealed record Disabled : Outcome;
    }

    internal sealed class Handler(
        AppDbContext db,
        PasswordVerifier passwords,
        AccessTokenIssuer tokens
    ) : IHandler
    {
        public async Task<Outcome> Handle(Request request, CancellationToken ct) =>
            request.Username.Contains('@')
                ? await SignInCompanyUser(
                    request.Username.Trim().ToLowerInvariant(),
                    request.Password,
                    ct
                )
                : await SignInPlatformAdmin(request.Username.Trim(), request.Password, ct);

        private async Task<Outcome> SignInPlatformAdmin(
            string userName,
            string password,
            CancellationToken ct
        )
        {
            var admin = await db
                .AdminUsers.AsNoTracking()
                .SingleOrDefaultAsync(a => a.UserName == userName, ct);
            if (!passwords.Verify(password, admin?.PasswordHash) || admin is null)
                return new Outcome.InvalidCredentials();

            var token = tokens.Issue(
                admin.Gid,
                UserRole.Admin,
                admin.FullName,
                email: null,
                companyId: null
            );
            return new Outcome.Success(
                new Response(
                    token.Value,
                    token.ExpiresAt,
                    admin.Gid,
                    UserRole.Admin,
                    admin.FullName,
                    null
                )
            );
        }

        private async Task<Outcome> SignInCompanyUser(
            string email,
            string password,
            CancellationToken ct
        )
        {
            var user = await db
                .Users.AsNoTracking()
                .Where(u => u.Email == email)
                .Select(u => new
                {
                    u.Gid,
                    u.FullName,
                    u.Email,
                    u.PasswordHash,
                    u.Role,
                    u.IsActive,
                    u.IsLocked,
                    CompanyId = db
                        .Companies.Where(c => c.Id == u.CompanyId)
                        .Select(c => c.Gid)
                        .Single(),
                })
                .SingleOrDefaultAsync(ct);

            if (!passwords.Verify(password, user?.PasswordHash) || user is null)
                return new Outcome.InvalidCredentials();

            if (user is not { IsActive: true, IsLocked: false })
                return new Outcome.Disabled();

            var token = tokens.Issue(
                user.Gid,
                user.Role,
                user.FullName,
                user.Email,
                user.CompanyId
            );
            return new Outcome.Success(
                new Response(
                    token.Value,
                    token.ExpiresAt,
                    user.Gid,
                    user.Role,
                    user.FullName,
                    user.CompanyId
                )
            );
        }
    }
}
