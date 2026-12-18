using K.Fixer.Persistence;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Startup.Services;

internal static class DatabaseServices
{
    private const string ConnectionStringName = "Main";

    extension(WebApplicationBuilder builder)
    {
        /// <summary>
        /// The API only reads and writes: the schema comes from Liquibase (db/) and reference data from K.Fixer.Seed,
        /// both run before the API starts.
        /// </summary>
        public void AddDatabase()
        {
            var connectionString = builder.Configuration.GetConnectionString(ConnectionStringName)
                ?? throw new InvalidOperationException(
                    $"Connection string '{ConnectionStringName}' is missing (ConnectionStrings__{ConnectionStringName})."
                );

            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(connectionString, npgsql =>
                    npgsql.CommandTimeout(30).EnableRetryOnFailure(3, TimeSpan.FromSeconds(5), null)
                )
            );

            builder
                .Services.AddHealthChecks()
                .AddDbContextCheck<AppDbContext>("database", tags: [HealthTags.Ready]);
        }
    }
}
