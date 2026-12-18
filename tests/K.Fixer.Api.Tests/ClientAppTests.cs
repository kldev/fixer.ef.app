using System.Net;
using K.Fixer.Api.Tests.Infrastructure;

namespace K.Fixer.Api.Tests;

[Collection(ApiCollection.Name)]
public sealed class ClientAppTests(ApiFactory api)
{
    [Theory]
    [InlineData("/")]
    [InlineData("/requests")]
    [InlineData("/companies/0d6c1a47-8a52-4a8e-9d6e-1c2b3a4d5e6f")]
    public async Task ShouldServeTheClientWithoutSigningIn(string path)
    {
        // Act
        var response = await api.CreateClient()
            .GetAsync(path, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains(ApiFactory.ClientIndexMarker, body);
        Assert.True(response.Headers.CacheControl?.NoCache);
    }

    [Fact]
    public async Task ShouldLetTheBrowserKeepHashedBundles()
    {
        // Act
        var response = await api.CreateClient()
            .GetAsync("/chunk-7BW3Wg2l.js", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(TimeSpan.FromDays(365), response.Headers.CacheControl?.MaxAge);
    }

    [Theory]
    [InlineData("/api/v1/no-such-route")]
    [InlineData("/api")]
    [InlineData("/health/unknown")]
    [InlineData("/missing-file.js")]
    public async Task ShouldNotAnswerApiOrFilePathsWithTheClient(string path)
    {
        // Act - signed in: anonymously the fallback authorization policy answers 401 before routing says 404.
        var response = await api.ClientFor(TestData.PlatformAdmin)
            .GetAsync(path, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain(ApiFactory.ClientIndexMarker, body);
    }

    [Fact]
    public async Task ShouldKeepMethodNotAllowedOnApiRoutes()
    {
        // Act
        var response = await api.ClientFor(TestData.PlatformAdmin)
            .PostAsync(ApiEndpoints.Auth.Me, null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    [Fact]
    public async Task ShouldNotServeTheClientForOtherMethods()
    {
        // Act
        var response = await api.CreateClient()
            .PostAsync("/requests", null, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
    }
}
