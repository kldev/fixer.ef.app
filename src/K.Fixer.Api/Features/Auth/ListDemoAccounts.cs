using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Handlers;
using K.Fixer.Domain.Users;
using K.Fixer.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace K.Fixer.Api.Features.Auth;

public static class ListDemoAccounts
{
    public sealed record Response(
        UserRole Role,
        string UserName,
        string FullName,
        string? CompanyName
    );

    // GET /api/v1/auth/demo-accounts - the accounts behind the sign-in page's demo buttons.
    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapGet(ApiEndpoints.Auth.DemoAccounts, Endpoint)
            .AllowAnonymous()
            .WithName("List demo accounts")
            .WithSummary("List the demo account of each role")
            .WithDescription(
                "One account per role that has one, in the order Admin, CompanyAdmin, Technician, Resident. Only with "
                    + "DemoSignIn:Enabled (development, showcase); otherwise 404, and the sign-in page shows no buttons."
            );

    private static async Task<Results<Ok<IReadOnlyList<Response>>, ProblemHttpResult>> Endpoint(
        IOptions<DemoSignInOptions> options,
        Handler handler,
        CancellationToken ct
    ) =>
        options.Value.Enabled ? TypedResults.Ok(await handler.Handle(ct)) : DemoAccounts.Disabled();

    internal sealed class Handler(AppDbContext db) : IHandler
    {
        public async Task<IReadOnlyList<Response>> Handle(CancellationToken ct)
        {
            var accounts = new List<Response>();
            foreach (var role in DemoAccounts.Roles)
                if (await DemoAccounts.FindAsync(db, role, ct) is { } account)
                    accounts.Add(
                        new Response(
                            account.Role,
                            account.UserName,
                            account.FullName,
                            account.CompanyName
                        )
                    );

            return accounts;
        }
    }
}
