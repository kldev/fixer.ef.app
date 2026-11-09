using K.Fixer.Persistence;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Common.Persistence;

/// <summary>
/// The API only reads and writes: the schema comes from Liquibase (db/) and reference data from K.Fixer.Seed, both run
/// before the API starts.
/// </summary>
internal static class DatabaseSetup
{
    private const string ConnectionStringName = "Main";

    public static IServiceCollection AddDatabase(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var connectionString =
            configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' is missing (ConnectionStrings__{ConnectionStringName})."
            );

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                npgsql =>
                    npgsql.CommandTimeout(30).EnableRetryOnFailure(3, TimeSpan.FromSeconds(5), null)
            )
        );

        services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database", tags: ["ready"]);
        return services;
    }
}
