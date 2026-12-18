using System.Net;
using K.Fixer.Api.Features.Auth;
using K.Fixer.Api.Tests.Infrastructure;
using K.Fixer.Domain.Users;
using Microsoft.AspNetCore.Mvc;

namespace K.Fixer.Api.Tests.Features.Auth;

[Collection(ApiCollection.Name)]
public sealed class LoginTests(ApiFactory api)
{
    [Fact]
    public async Task ShouldSignInCompanyUserAndDescribeThemInTheToken()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var client = api.CreateClient();

        // Act
        var response = await client.PostJsonAsync(
            ApiEndpoints.Auth.Login,
            new Login.Request(company.Technician.Email!.ToUpperInvariant(), TestData.Password)
        );

        // Assert
        var session = await response.ReadAsync<Login.Response>();
        Assert.Equal(company.Technician.UserId, session.UserId);
        Assert.Equal(UserRole.Technician, session.Role);
        Assert.Equal(company.CompanyId, session.CompanyId);
        Assert.Equal(api.Clock.GetUtcNow().AddHours(6), session.ExpiresAt);

        client.DefaultRequestHeaders.Authorization = new("Bearer", session.AccessToken);
        var me = await client.GetJsonAsync<GetCurrentUser.Response>(ApiEndpoints.Auth.Me);
        Assert.Equal(
            new GetCurrentUser.Response(
                company.Technician.UserId,
                UserRole.Technician,
                company.Technician.FullName,
                company.Technician.Email,
                company.CompanyId
            ),
            me
        );
    }

    [Fact]
    public async Task ShouldSignInPlatformAdminByUserName()
    {
        // Arrange
        var userName = $"admin-{Guid.NewGuid():N}";
        await api.InDbAsync(async db =>
        {
            db.AdminUsers.Add(AdminUser.Create(userName, TestData.PasswordHash, "Platform Admin"));
            await db.SaveChangesAsync();
        });

        // Act
        var response = await api.CreateClient()
            .PostJsonAsync(ApiEndpoints.Auth.Login, new Login.Request(userName, TestData.Password));

        // Assert
        var session = await response.ReadAsync<Login.Response>();
        Assert.Equal(UserRole.Admin, session.Role);
        Assert.Null(session.CompanyId);
    }

    [Fact]
    public async Task ShouldAnswerWrongPasswordAndUnknownUserTheSameWay()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var client = api.CreateClient();

        // Act
        var wrongPassword = await client.PostJsonAsync(
            ApiEndpoints.Auth.Login,
            new Login.Request(company.Resident.Email!, "not the password")
        );
        var unknownUser = await client.PostJsonAsync(
            ApiEndpoints.Auth.Login,
            new Login.Request($"{Guid.NewGuid():N}@nowhere.local", TestData.Password)
        );

        // Assert
        var first = await wrongPassword.ReadAsync<ProblemDetails>(HttpStatusCode.Unauthorized);
        var second = await unknownUser.ReadAsync<ProblemDetails>(HttpStatusCode.Unauthorized);
        Assert.Equal(first.Title, second.Title);
        Assert.Equal("auth.invalid-credentials", second.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task ShouldRefuseLockedAccountOnlyAfterThePasswordMatched()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var locked = await api.AddUserAsync(company, UserRole.Technician, u =>
            u.Lock(api.Clock.GetUtcNow())
        );
        var client = api.CreateClient();

        // Act
        var withPassword = await client.PostJsonAsync(
            ApiEndpoints.Auth.Login,
            new Login.Request(locked.Email!, TestData.Password)
        );
        var withoutPassword = await client.PostJsonAsync(
            ApiEndpoints.Auth.Login,
            new Login.Request(locked.Email!, "guess")
        );

        // Assert
        var problem = await withPassword.ReadAsync<ProblemDetails>(HttpStatusCode.Forbidden);
        Assert.Equal("auth.account-disabled", problem.Extensions["code"]?.ToString());
        Assert.Equal(HttpStatusCode.Unauthorized, withoutPassword.StatusCode);
    }

    [Fact]
    public async Task ShouldRejectEmptyCredentials()
    {
        // Act
        var response = await api.CreateClient()
            .PostJsonAsync(ApiEndpoints.Auth.Login, new Login.Request("", ""));

        // Assert
        await response.AssertValidationErrorAsync(
            nameof(Login.Request.Username),
            nameof(Login.Request.Password)
        );
    }

    [Fact]
    public async Task ShouldRejectAnonymousCallToMe()
    {
        // Act
        var response = await api.CreateClient()
            .GetAsync(ApiEndpoints.Auth.Me, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ShouldRejectTokenOfUserDeactivatedAfterSigningIn()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var client = api.ClientFor(company.Admin);
        await api.InDbAsync(async db =>
        {
            var admin = await db.Users.FindAsync(company.Admin.Id);
            admin!.Deactivate(api.Clock.GetUtcNow());
            await db.SaveChangesAsync();
        });

        // Act
        var response = await client.GetAsync(
            ApiEndpoints.MyCompany.Buildings,
            TestContext.Current.CancellationToken
        );

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}

[Collection(ApiCollection.Name)]
public sealed class TokenLifetimeTests(ApiFactory api)
{
    [Fact]
    public async Task ShouldRejectExpiredToken()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var client = api.ClientFor(company.Admin);

        // Act
        api.Clock.Advance(TimeSpan.FromHours(7));
        var response = await client.GetAsync(
            ApiEndpoints.Auth.Me,
            TestContext.Current.CancellationToken
        );

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
