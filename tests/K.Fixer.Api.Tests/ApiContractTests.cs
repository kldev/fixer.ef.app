using System.Net;
using System.Text.Json;
using K.Fixer.Api.Common.ClientApp;
using K.Fixer.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace K.Fixer.Api.Tests;

[Collection(ApiCollection.Name)]
public sealed class ApiContractTests(ApiFactory api)
{
    [Fact]
    public void ShouldVersionEveryApplicationRouteInTheUrl()
    {
        // Arrange
        var routes = api
            .Services.GetRequiredService<EndpointDataSource>()
            .Endpoints.OfType<RouteEndpoint>()
            .Select(e => "/" + e.RoutePattern.RawText!.TrimStart('/'))
            .ToList();

        // Assert
        Assert.NotEmpty(routes);
        Assert.All(
            routes.Where(r =>
                !r.StartsWith("/health/", StringComparison.Ordinal)
                && r != "/" + ClientApp.FallbackRoute
            ),
            r => Assert.StartsWith(ApiEndpoints.Base + "/", r)
        );
    }

    [Fact]
    public async Task ShouldAnswerHealthChecksWithoutSigningIn()
    {
        // Act
        var live = await api.CreateClient()
            .GetAsync("/health/live", TestContext.Current.CancellationToken);
        var ready = await api.CreateClient()
            .GetAsync("/health/ready", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
    }

    [Fact]
    public async Task ShouldHideTheApiDocumentationOutsideDevelopment()
    {
        // Act
        var response = await api.ClientFor(TestData.PlatformAdmin)
            .GetAsync("/openapi/v1.json", TestContext.Current.CancellationToken);
        var routes = api
            .Services.GetRequiredService<EndpointDataSource>()
            .Endpoints.OfType<RouteEndpoint>()
            .Select(e => e.RoutePattern.RawText ?? "");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain(routes, r =>
            r.Contains("openapi") || r.StartsWith("/docs", StringComparison.Ordinal)
        );
    }

    [Fact]
    public async Task ShouldDescribeTheApiWhenTheDocumentationIsSwitchedOn()
    {
        // Arrange
        await using var withDocs = api.WithWebHostBuilder(b =>
            b.UseSetting("ScalarVisible", "true")
        );

        // Act
        var response = await withDocs
            .CreateClient()
            .GetAsync("/openapi/v1.json", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(response.IsSuccessStatusCode, body);
        using var document = JsonDocument.Parse(body);

        // Assert
        var root = document.RootElement;
        var schemas = root.GetProperty("components")
            .GetProperty("schemas")
            .EnumerateObject()
            .Select(s => s.Name)
            .ToList();
        Assert.Contains("LoginRequest", schemas);
        Assert.Contains("ReportRequestRequest", schemas);
        Assert.DoesNotContain("Request", schemas); // nested slice types must not collapse into one schema
        // ...generic arguments included: each paged list documents its own items.
        Assert.Contains("PageResponseOfGetAssignedRequestsResponse", schemas);
        Assert.Contains("PageResponseOfGetCompanyRequestsResponse", schemas);
        Assert.DoesNotContain("PageResponseOfResponse", schemas);
        Assert.DoesNotContain(schemas, s => s.StartsWith("Nullable", StringComparison.Ordinal));

        // Numbers are not also strings (the generated client would type them number | string).
        Assert.DoesNotContain("\"string\"", IntegerTypes(root));

        var login = root.GetProperty("paths")
            .GetProperty(ApiEndpoints.Auth.Login)
            .GetProperty("post");
        Assert.False(
            login.TryGetProperty("security", out _),
            "The public login must not ask for a token."
        );

        var me = root.GetProperty("paths").GetProperty(ApiEndpoints.Auth.Me).GetProperty("get");
        Assert.True(me.TryGetProperty("security", out _));

        var tags = root.GetProperty("tags")
            .EnumerateArray()
            .Select(t => t.GetProperty("name").GetString())
            .ToList();
        Assert.Equal(ApiTags.All.Select(t => t.Name), tags);
    }

    /// <summary>Every "type" in the document that includes "integer", as raw JSON.</summary>
    private static string IntegerTypes(JsonElement element) =>
        element.ValueKind switch
        {
            JsonValueKind.Object => string.Concat(
                element
                    .EnumerateObject()
                    .Select(p =>
                        p is { Name: "type", Value.ValueKind: JsonValueKind.Array }
                        && p.Value.GetRawText().Contains("integer")
                            ? p.Value.GetRawText()
                            : IntegerTypes(p.Value)
                    )
            ),
            JsonValueKind.Array => string.Concat(element.EnumerateArray().Select(IntegerTypes)),
            _ => "",
        };

    [Fact]
    public async Task ShouldAnswerUnknownRouteWithProblemDetails()
    {
        // Act
        var response = await api.ClientFor(TestData.PlatformAdmin)
            .GetAsync($"{ApiEndpoints.Base}/nothing-here", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
