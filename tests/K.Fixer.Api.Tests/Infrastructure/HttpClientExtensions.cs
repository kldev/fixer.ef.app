using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using K.Fixer.Api.Common.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace K.Fixer.Api.Tests.Infrastructure;

public static class HttpClientExtensions
{
    /// <summary>The API writes enums as strings.</summary>
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>A client signed in as <paramref name="user"/> with a token the application itself issues.</summary>
    public static HttpClient ClientFor(this ApiFactory api, TestUser user)
    {
        var token = api
            .Services.GetRequiredService<AccessTokenIssuer>()
            .Issue(user.UserId, user.Role, user.FullName, user.Email, user.CompanyId);

        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            token.Value
        );
        return client;
    }

    public static async Task<T> ReadAsync<T>(
        this HttpResponseMessage response,
        HttpStatusCode expected = HttpStatusCode.OK
    )
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == expected,
            $"Expected {expected}, got {(int)response.StatusCode}: {body}"
        );
        return JsonSerializer.Deserialize<T>(body, Json)
            ?? throw new InvalidOperationException("Empty body.");
    }

    public static Task<HttpResponseMessage> PostJsonAsync<T>(
        this HttpClient client,
        string url,
        T body
    ) => client.PostAsJsonAsync(url, body, Json);

    public static Task<HttpResponseMessage> PutJsonAsync<T>(
        this HttpClient client,
        string url,
        T body
    ) => client.PutAsJsonAsync(url, body, Json);

    public static Task<T?> GetJsonAsync<T>(this HttpClient client, string url) =>
        client.GetFromJsonAsync<T>(url, Json);

    /// <summary>Asserts a 409 problem with the given business rule code.</summary>
    public static async Task AssertConflictAsync(this HttpResponseMessage response, string code)
    {
        var problem = await response.ReadAsync<ProblemDetails>(HttpStatusCode.Conflict);
        Assert.Equal(code, problem.Extensions["code"]?.ToString());
    }

    /// <summary>Asserts a 400 whose errors are about exactly <paramref name="fields"/> (compared case-insensitively).</summary>
    public static async Task AssertValidationErrorAsync(
        this HttpResponseMessage response,
        params string[] fields
    )
    {
        var problem = await response.ReadAsync<ValidationProblemDetails>(HttpStatusCode.BadRequest);
        Assert.Equal(
            fields.Select(f => f.ToLowerInvariant()).Order(),
            problem.Errors.Keys.Select(k => k.ToLowerInvariant()).Order()
        );
    }
}
