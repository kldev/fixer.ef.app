using JetBrains.Annotations;
using K.Fixer.Persistence.Seeding;

namespace K.Fixer.Seed;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    /// <summary>Also fill an empty database with demo companies, buildings and accounts (password "fixer777"). Never in production.</summary>
    [UsedImplicitly(ImplicitUseKindFlags.Assign)] // Set by the configuration binder only.
    public bool Showcase { get; init; }

    /// <summary>How many maintenance requests the showcase data adds to an empty request table (0 to 100 000).</summary>
    [UsedImplicitly(ImplicitUseKindFlags.Assign)] // Set by the configuration binder only.
    public int MaintenanceRequests { get; init; } = ShowcaseSeeder.DefaultMaintenanceRequests;

    /// <summary>How long to wait for the database to accept connections before giving up (0 to 10 minutes).</summary>
    [UsedImplicitly(ImplicitUseKindFlags.Assign)] // Set by the configuration binder only.
    public TimeSpan WaitForDatabase { get; init; } = TimeSpan.FromSeconds(60);
}
