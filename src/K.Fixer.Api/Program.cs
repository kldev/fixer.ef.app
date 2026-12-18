using K.Fixer.Api.Common.ClientApp;
using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Api.Common.OpenApi;
using K.Fixer.Api.Startup.Pipeline;
using K.Fixer.Api.Startup.Services;

var builder = WebApplication.CreateBuilder(args);
{
    builder.AddDatabase();
    builder.AddAuth();
    builder.AddApi();
    builder.AddApiDocs();
    builder.AddClientApp();
}

var app = builder.Build();
{
    app.UseRequestPipeline();
    app.MapHealth();
    app.MapApiDocs();
    app.MapEndpoints();
    app.MapClientApp();
}

await app.RunAsync();
