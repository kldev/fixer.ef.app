using K.Fixer.Seed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

// Data the schema does not carry: dictionary rows mirroring the enums, and on request the showcase data.
// A one-off process after the migrations (db/, Liquibase) and before the API; safe to run again - it only adds
// what is missing. Exit code 0 = done, anything else = the deployment must stop.

var builder = Host.CreateApplicationBuilder(args);
{
    builder.AddSeedOptions();
    builder.AddDatabase();
    builder.Services.AddSingleton(TimeProvider.System);
    builder.Services.AddScoped<SeedRun>();
}

using var host = builder.Build();
var stopping = host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;

await using var scope = host.Services.CreateAsyncScope();
await scope.ServiceProvider.GetRequiredService<SeedRun>().ExecuteAsync(stopping);
