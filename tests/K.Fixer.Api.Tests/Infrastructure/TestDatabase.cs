using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Images;
using DotNet.Testcontainers.Networks;
using Npgsql;
using Testcontainers.PostgreSql;

namespace K.Fixer.Api.Tests.Infrastructure;

/// <summary>
/// PostgreSQL with the schema made the way production makes it: the migration image (db/Dockerfile, Liquibase)
/// applies db/changelog. The API never migrates, so a changeset missing from the changelog fails the tests.
/// </summary>
internal sealed class TestDatabase : IAsyncDisposable
{
    private const string Alias = "postgres";
    private const string Name = "wefix";
    private const string User = "wefix";
    private const string Password = "wefix";

    private readonly INetwork _network = new NetworkBuilder().Build();
    private readonly PostgreSqlContainer _postgres;

    public TestDatabase()
    {
        // Same image as showcase/docker-compose.yml.
        _postgres = new PostgreSqlBuilder("postgres:18-alpine")
            .WithDatabase(Name)
            .WithUsername(User)
            .WithPassword(Password)
            .WithNetwork(_network)
            .WithNetworkAliases(Alias)
            .Build();
    }

    public string ConnectionString => _postgres.GetConnectionString();

    public async Task StartAsync()
    {
        await _network.CreateAsync();
        await _postgres.StartAsync();
        await LiquibaseAsync(Name, "update");
    }

    /// <summary>A connection string to another database on the same server (created empty, not migrated).</summary>
    public async Task<string> CreateDatabaseAsync(string name)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", connection);
        await command.ExecuteNonQueryAsync();
        return new NpgsqlConnectionStringBuilder(ConnectionString)
        {
            Database = name,
        }.ConnectionString;
    }

    /// <summary>Runs the migration image against <paramref name="database"/>, e.g. "update" or "update-count", "--count=1".</summary>
    public async Task LiquibaseAsync(string database, params string[] command)
    {
        var migrate = new ContainerBuilder(await MigrationImageAsync())
            .WithNetwork(_network)
            .WithEnvironment("LIQUIBASE_COMMAND_URL", $"jdbc:postgresql://{Alias}:5432/{database}")
            .WithEnvironment("LIQUIBASE_COMMAND_USERNAME", User)
            .WithEnvironment("LIQUIBASE_COMMAND_PASSWORD", Password)
            .WithCommand(command)
            .Build();
        await using (migrate)
        {
            try
            {
                await migrate.StartAsync();
            }
            catch (ContainerNotRunningException)
            {
                // A one-off container: Testcontainers reports "exited" while waiting for it to start.
                // Done or failed - the exit code below decides.
            }

            if (await migrate.GetExitCodeAsync() != 0)
            {
                var (stdout, stderr) = await migrate.GetLogsAsync();
                throw new InvalidOperationException(
                    $"Liquibase {string.Join(' ', command)} failed:\n{stdout}\n{stderr}"
                );
            }
        }
    }

    private static readonly Lazy<Task<IFutureDockerImage>> MigrationImage = new(async () =>
    {
        var image = new ImageFromDockerfileBuilder()
            .WithDockerfileDirectory(Path.Combine(RepositoryRoot.Path, "db"))
            .WithName("wefix-migrate:tests")
            .WithCleanUp(false) // kept for the next run; Docker rebuilds only the changed layers
            .Build();
        await image.CreateAsync();
        return image;
    });

    private static Task<IFutureDockerImage> MigrationImageAsync() => MigrationImage.Value;

    public async ValueTask DisposeAsync()
    {
        await _postgres.DisposeAsync();
        await _network.DisposeAsync();
    }
}

internal static class RepositoryRoot
{
    /// <summary>The directory with K.Fixer.slnx, found from the test binaries upwards.</summary>
    public static string Path { get; } = Find();

    private static string Find()
    {
        for (
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            dir is not null;
            dir = dir.Parent
        )
        {
            if (File.Exists(System.IO.Path.Combine(dir.FullName, "K.Fixer.slnx")))
                return dir.FullName;
        }

        throw new InvalidOperationException(
            "K.Fixer.slnx not found above " + AppContext.BaseDirectory
        );
    }
}
