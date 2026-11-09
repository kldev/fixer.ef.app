using JetBrains.Annotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace K.Fixer.Persistence;

/// <summary>
/// Lets `dotnet ef` build the context without starting the API (which needs secrets and a database).
/// Migrations are generated from the model only; the connection string is never used for that.
/// </summary>
[UsedImplicitly] // dotnet ef finds it by the interface.
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args) =>
        new(
            new DbContextOptionsBuilder<AppDbContext>()
                .UseNpgsql(
                    Environment.GetEnvironmentVariable("ConnectionStrings__Main")
                        ?? "Host=localhost;Port=5432;Database=kfixer;Username=db_user;Password=db_pass"
                )
                .Options
        );
}
