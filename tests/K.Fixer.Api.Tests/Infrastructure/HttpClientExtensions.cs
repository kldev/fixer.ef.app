using System.Net;
using System.Net.Http.Headers;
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

    extension(ApiFactory api)
    {
        /// <summary>A client signed in as <paramref name="user"/> with a token the application itself issues.</summary>
        public HttpClient ClientFor(TestUser user)
        {
            var token = api
                .Services.GetRequiredService<AccessTokenIssuer>()
                .Issue(
                    new CurrentUser(
                        user.UserId,
                        user.Role,
                        user.FullName,
                        user.Email,
                        user.CompanyId
                    )
                );

            var client = api.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                token.Value
            );
            return client;
        }
    }

    extension(HttpResponseMessage response)
    {
        public async Task<T> ReadAsync<T>(HttpStatusCode expected = HttpStatusCode.OK)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(
                response.StatusCode == expected,
                $"Expected {expected}, got {(int)response.StatusCode}: {body}"
            );
            return JsonSerializer.Deserialize<T>(body, Json)
                ?? throw new InvalidOperationException("Empty body.");
        }
    }

    extension(HttpClient client)
    {
        public Task<HttpResponseMessage> PostJsonAsync<T>(string url, T body) =>
            client.PostAsJsonAsync(url, body, Json);

        public Task<HttpResponseMessage> PutJsonAsync<T>(string url, T body) =>
            client.PutAsJsonAsync(url, body, Json);

        public Task<T?> GetJsonAsync<T>(string url) => client.GetFromJsonAsync<T>(url, Json);
    }

    extension(HttpResponseMessage response)
    {
        /// <summary>Asserts a 409 problem with the given business rule code.</summary>
        public async Task AssertConflictAsync(string code)
        {
            var problem = await response.ReadAsync<ProblemDetails>(HttpStatusCode.Conflict);
            Assert.Equal(code, problem.Extensions["code"]?.ToString());
        }

        /// <summary>Asserts a 400 whose errors are about exactly <paramref name="fields"/> (compared case-insensitively).</summary>
        public async Task AssertValidationErrorAsync(params string[] fields)
        {
            var problem = await response.ReadAsync<ValidationProblemDetails>(
                HttpStatusCode.BadRequest
            );
            Assert.Equal(
                fields.Select(f => f.ToLowerInvariant()).Order(),
                problem.Errors.Keys.Select(k => k.ToLowerInvariant()).Order()
            );
        }
    }
}
