using K.Fixer.Persistence;
using K.Fixer.Persistence.Seeding;
using K.Fixer.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

// Data the schema does not carry: dictionary rows mirroring the enums, and on request the showcase data.
// A one-off process after the migrations (db/, Liquibase) and before the API; safe to run again - it only adds
// what is missing. Exit code 0 = done, anything else = the deployment must stop.

var builder = Host.CreateApplicationBuilder(args);

// Thousands of INSERTs: EF Core's command log would drown the seed's own lines (override: Logging__LogLevel__...).
builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);

builder
    .Services.AddOptions<SeedOptions>()
    .BindConfiguration(SeedOptions.SectionName)
    .Validate(
        o => o.WaitForDatabase >= TimeSpan.Zero && o.WaitForDatabase <= TimeSpan.FromMinutes(10),
        "Seed:WaitForDatabase must be between 0 and 10 minutes."
    )
    .Validate(
        o => o.MaintenanceRequests is >= 0 and <= 100_000,
        "Seed:MaintenanceRequests must be between 0 and 100 000."
    )
    .ValidateOnStart();

const string connectionStringName = "Main";
var connectionString =
    builder.Configuration.GetConnectionString(connectionStringName)
    ?? throw new InvalidOperationException(
        $"Connection string '{connectionStringName}' is missing (ConnectionStrings__{connectionStringName})."
    );
builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connectionString));

using var host = builder.Build();
var options = host.Services.GetRequiredService<IOptions<SeedOptions>>().Value;
var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Seed");
var lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
var ct = lifetime.ApplicationStopping;

await using var scope = host.Services.CreateAsyncScope();
var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

await WaitForDatabaseAsync(db, options.WaitForDatabase, logger, ct);

await ReferenceDataSeeder.SeedAsync(db, ct);
logger.LogInformation("Reference data is up to date");

if (options.Showcase)
{
    await ShowcaseSeeder.SeedAsync(
        db,
        TimeProvider.System.GetUtcNow(),
        options.MaintenanceRequests,
        ct
    );
    logger.LogInformation(
        "Showcase data is in place (up to {Count} maintenance requests)",
        options.MaintenanceRequests
    );
}

return 0;

static async Task WaitForDatabaseAsync(
    AppDbContext db,
    TimeSpan timeout,
    ILogger logger,
    CancellationToken ct
)
{
    var deadline = DateTimeOffset.UtcNow + timeout;
    while (!await db.Database.CanConnectAsync(ct))
    {
        if (DateTimeOffset.UtcNow >= deadline)
            throw new TimeoutException(
                $"The database did not accept connections within {timeout}."
            );

        logger.LogInformation("Waiting for the database");
        await Task.Delay(TimeSpan.FromSeconds(2), ct);
    }
}
