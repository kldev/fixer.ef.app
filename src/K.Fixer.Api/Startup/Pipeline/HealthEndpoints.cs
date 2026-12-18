using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace K.Fixer.Api.Startup.Pipeline;

internal static class HealthEndpoints
{
    extension(WebApplication app)
    {
        /// <summary>Liveness: the process answers. Readiness: it can also reach the database.</summary>
        public void MapHealth()
        {
            app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false })
                .AllowAnonymous();
            app.MapHealthChecks(
                    "/health/ready",
                    new HealthCheckOptions { Predicate = c => c.Tags.Contains(HealthTags.Ready) }
                )
                .AllowAnonymous();
        }
    }
}
