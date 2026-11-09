using K.Fixer.Api.Tests.Infrastructure;
using K.Fixer.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace K.Fixer.Api.Tests.Persistence;

/// <summary>
/// The schema reaches a database only through Liquibase (db/changelog). EF Core migrations are where its SQL comes
/// from (scripts/migration-sql.sh), so the three must agree: model = migrations = changesets.
/// </summary>
public sealed class ChangelogTests
{
    private static readonly string ChangelogDir = Path.Combine(
        RepositoryRoot.Path,
        "db",
        "changelog"
    );

    private static AppDbContext Model() =>
        new(
            new DbContextOptionsBuilder<AppDbContext>()
                .UseNpgsql("Host=localhost;Database=model-only")
                .Options
        );

    [Fact]
    public void ShouldHaveAMigrationForEveryModelChange()
    {
        // Arrange
        using var db = Model();

        // Act
        var pending = db.Database.HasPendingModelChanges();

        // Assert
        Assert.False(
            pending,
            "The model changed without a migration: scripts/add-migration.sh <Name>"
        );
    }

    [Fact]
    public void ShouldHaveAChangesetForEveryMigrationInOrder()
    {
        // Arrange
        using var db = Model();
        var migrations = db.GetService<IMigrationsAssembly>().Migrations.Keys.Order().ToList();
        var master = File.ReadAllText(Path.Combine(ChangelogDir, "db.changelog-master.yaml"));

        // Act
        var included = master
            .Split('\n')
            .Select(l => l.Trim())
            .Where(l => l.StartsWith("file: migrations/", StringComparison.Ordinal))
            .Select(l => Path.GetFileNameWithoutExtension(l["file: migrations/".Length..]))
            .ToList();

        // Assert
        Assert.Equal(migrations, included);
        Assert.All(
            migrations,
            m =>
                Assert.True(
                    File.Exists(Path.Combine(ChangelogDir, "migrations", m + ".sql")),
                    $"No changeset for {m}: scripts/migration-sql.sh"
                )
        );
    }

    [Fact]
    public void ShouldLeaveTheEfHistoryTableOutOfTheChangesets()
    {
        // Act
        var withHistory = Directory
            .EnumerateFiles(Path.Combine(ChangelogDir, "migrations"), "*.sql")
            .Where(f => File.ReadAllText(f).Contains("__EFMigrationsHistory"))
            .ToList();

        // Assert - Liquibase keeps the history (databasechangelog); EF's table would only mislead.
        Assert.Empty(withHistory);
    }
}
