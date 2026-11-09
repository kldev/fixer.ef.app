using System.Text.Json.Serialization;
using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.ClientApp;
using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Api.Common.Errors;
using K.Fixer.Api.Common.Handlers;
using K.Fixer.Api.Common.OpenApi;
using K.Fixer.Api.Common.Persistence;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);
{
    builder.Services.AddSingleton(TimeProvider.System);
    builder.Services.AddDatabase(builder.Configuration);
    builder.Services.AddAppAuthentication();

    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<ApiExceptionHandler>();
    builder.Services.AddValidation();
    builder.Services.ConfigureHttpJsonOptions(o =>
    {
        o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
        // Numbers are numbers: the web defaults also accept "5", and the document then types every int as
        // integer-or-string, which the generated client (web/, orval) carries over as number | string.
        o.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
    });
    builder.Services.AddApiDocumentation();
    builder.Services.AddHandlers();
    builder.Services.AddClientApp();
}

var app = builder.Build();
{
    app.UseExceptionHandler();
    app.UseStatusCodePages();
    app.UseClientAppFiles();
    app.UseAuthentication();
    app.UseAuthorization();

    // Liveness: the process answers. Readiness: it can also reach the database.
    app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false })
        .AllowAnonymous();
    app.MapHealthChecks(
            "/health/ready",
            new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") }
        )
        .AllowAnonymous();

    app.MapApiDocumentation();
    app.MapEndpoints();
    app.MapClientAppFallback();
}
await app.RunAsync();
