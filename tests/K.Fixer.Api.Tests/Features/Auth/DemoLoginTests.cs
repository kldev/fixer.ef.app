using System.Net;
using K.Fixer.Api.Features.Auth;
using K.Fixer.Api.Tests.Infrastructure;
using K.Fixer.Domain.Users;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;

namespace K.Fixer.Api.Tests.Features.Auth;

[Collection(ApiCollection.Name)]
public sealed class DemoLoginTests(ApiFactory api)
{
    private WebApplicationFactory<Program> WithDemoSignIn() =>
        api.WithWebHostBuilder(b => b.UseSetting("DemoSignIn:Enabled", "true"));

    [Fact]
    public async Task ShouldSignInAsTheListedAccountOfEachRole()
    {
        // Arrange - every role has at least one account in the shared database.
        await api.CreateCompanyAsync();
        await api.InDbAsync(async db =>
        {
            db.AdminUsers.Add(
                AdminUser.Create($"admin-{Guid.NewGuid():N}", TestData.PasswordHash, "Demo Admin")
            );
            await db.SaveChangesAsync();
        });
        await using var host = WithDemoSignIn();
        var client = host.CreateClient();

        // Act
        var accounts = (
            await client.GetJsonAsync<List<ListDemoAccounts.Response>>(
                ApiEndpoints.Auth.DemoAccounts
            )
        )!;

        // Assert
        Assert.Equal(
            [UserRole.Admin, UserRole.CompanyAdmin, UserRole.Technician, UserRole.Resident],
            accounts.Select(a => a.Role)
        );
        foreach (var account in accounts)
        {
            var response = await client.PostJsonAsync(
                ApiEndpoints.Auth.DemoLogin,
                new DemoLogin.Request(account.Role)
            );
            var session = await response.ReadAsync<Login.Response>();
            Assert.Equal(account.Role, session.Role);
            Assert.Equal(account.FullName, session.FullName);

            client.DefaultRequestHeaders.Authorization = new("Bearer", session.AccessToken);
            var me = await client.GetJsonAsync<GetCurrentUser.Response>(ApiEndpoints.Auth.Me);
            Assert.Equal(session.UserId, me!.UserId);
            client.DefaultRequestHeaders.Authorization = null;
        }
    }

    [Fact]
    public async Task ShouldAnswerNotFoundWhenDemoSignInIsOff()
    {
        // Arrange - the default: off.
        var client = api.CreateClient();

        // Act
        var list = await client.GetAsync(
            ApiEndpoints.Auth.DemoAccounts,
            TestContext.Current.CancellationToken
        );
        var login = await client.PostJsonAsync(
            ApiEndpoints.Auth.DemoLogin,
            new DemoLogin.Request(UserRole.CompanyAdmin)
        );

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, list.StatusCode);
        var problem = await login.ReadAsync<ProblemDetails>(HttpStatusCode.NotFound);
        Assert.Equal("auth.demo-disabled", problem.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task ShouldRequireTheRole()
    {
        // Arrange
        await using var host = WithDemoSignIn();

        // Act
        var response = await host.CreateClient()
            .PostJsonAsync(ApiEndpoints.Auth.DemoLogin, new DemoLogin.Request(null));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
