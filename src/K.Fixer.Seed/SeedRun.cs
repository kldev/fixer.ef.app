using K.Fixer.Persistence;
using K.Fixer.Persistence.Seeding;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace K.Fixer.Seed;

/// <summary>One run: wait for the database, add the missing reference data and, when asked, the showcase data.</summary>
internal sealed class SeedRun(
    AppDbContext db,
    IOptions<SeedOptions> options,
    TimeProvider clock,
    ILogger<SeedRun> logger
)
{
    public async Task ExecuteAsync(CancellationToken ct)
    {
        await WaitForDatabaseAsync(options.Value.WaitForDatabase, ct);

        await ReferenceDataSeeder.SeedAsync(db, ct);
        logger.LogInformation("Reference data is up to date");

        if (!options.Value.Showcase)
            return;

        var requests = options.Value.MaintenanceRequests;
        await ShowcaseSeeder.SeedAsync(db, clock.GetUtcNow(), requests, ct);
        logger.LogInformation(
            "Showcase data is in place (up to {Count} maintenance requests)",
            requests
        );
    }

    private async Task WaitForDatabaseAsync(TimeSpan timeout, CancellationToken ct)
    {
        var deadline = clock.GetUtcNow() + timeout;
        while (!await db.Database.CanConnectAsync(ct))
        {
            if (clock.GetUtcNow() >= deadline)
                throw new TimeoutException(
                    $"The database did not accept connections within {timeout}."
                );

            logger.LogInformation("Waiting for the database");
            await Task.Delay(TimeSpan.FromSeconds(2), clock, ct);
        }
    }
}
