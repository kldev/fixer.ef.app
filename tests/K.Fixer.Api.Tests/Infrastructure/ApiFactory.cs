using JetBrains.Annotations;
using K.Fixer.Persistence;
using K.Fixer.Persistence.Seeding;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace K.Fixer.Api.Tests.Infrastructure;

/// <summary>
/// One API host and one PostgreSQL container for the whole collection. Tests stay independent by creating
/// their own company, buildings and people (<see cref="TestData"/>), never by relying on seeded rows.
/// </summary>
[UsedImplicitly] // xUnit creates the collection fixture.
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly TestDatabase _database = new();

    /// <summary>The PostgreSQL server of the collection, migrated by Liquibase.</summary>
    internal TestDatabase Database => _database;

    /// <summary>Frozen clock shared by the collection: assert against <c>Clock.GetUtcNow()</c>, not a literal date.</summary>
    public FakeTimeProvider Clock { get; } =
        new(new DateTimeOffset(2026, 1, 15, 9, 0, 0, TimeSpan.Zero));

    private string ConnectionString => _database.ConnectionString;

    /// <summary>
    /// Stand-in for the built Angular client: the tests must not depend on whether web/ was built into wwwroot.
    /// </summary>
    private readonly DirectoryInfo _webRoot = Directory.CreateTempSubdirectory("k-fixer-web-");

    public const string ClientIndexMarker = "<!-- k-fixer client -->";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        File.WriteAllText(
            Path.Combine(_webRoot.FullName, "index.html"),
            $"<!doctype html><html><body>{ClientIndexMarker}</body></html>"
        );
        File.WriteAllText(Path.Combine(_webRoot.FullName, "chunk-7BW3Wg2l.js"), "// bundle");
        builder.UseWebRoot(_webRoot.FullName);

        // UseSetting: Program reads the connection string before Build().
        builder.UseSetting("ConnectionStrings:Main", ConnectionString);
        builder.UseSetting("Jwt:Key", "integration-tests-signing-key-0123456789");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }

    public async ValueTask InitializeAsync()
    {
        await _database.StartAsync();
        // What K.Fixer.Seed adds before the API starts in a deployment (no showcase data).
        await InDbAsync(db => ReferenceDataSeeder.SeedAsync(db, CancellationToken.None));
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
        _webRoot.Delete(recursive: true);
    }

    /// <summary>Direct database access for arranging data and checking what the API does not show.</summary>
    public async Task<T> InDbAsync<T>(Func<AppDbContext, Task<T>> action)
    {
        await using var scope = Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    public Task InDbAsync(Func<AppDbContext, Task> action) =>
        InDbAsync(async db =>
        {
            await action(db);
            return true;
        });
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "Api";
}
