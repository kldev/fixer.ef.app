using K.Fixer.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace K.Fixer.Seed;

internal static class SeedServices
{
    private const string ConnectionStringName = "Main";

    extension(HostApplicationBuilder builder)
    {
        public void AddSeedOptions() =>
            builder
                .Services.AddOptions<SeedOptions>()
                .BindConfiguration(SeedOptions.SectionName)
                .Validate(
                    o =>
                        o.WaitForDatabase >= TimeSpan.Zero
                        && o.WaitForDatabase <= TimeSpan.FromMinutes(10),
                    "Seed:WaitForDatabase must be between 0 and 10 minutes."
                )
                .Validate(
                    o => o.MaintenanceRequests is >= 0 and <= 100_000,
                    "Seed:MaintenanceRequests must be between 0 and 100 000."
                )
                .ValidateOnStart();

        public void AddDatabase()
        {
            var connectionString = builder.Configuration.GetConnectionString(ConnectionStringName)
                ?? throw new InvalidOperationException(
                    $"Connection string '{ConnectionStringName}' is missing (ConnectionStrings__{ConnectionStringName})."
                );
            builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connectionString));

            // Thousands of INSERTs: EF Core's command log would drown the seed's own lines
            // (override: Logging__LogLevel__...).
            builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);
        }
    }
}
