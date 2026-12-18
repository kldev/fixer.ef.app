using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Routing.Constraints;

namespace K.Fixer.Api.Common.ClientApp;

/// <summary>
/// The Angular client (web/) built into wwwroot and served by this host: files as they are, every other GET outside
/// the API answered with index.html so the client router handles deep links (/requests, /companies...).
/// </summary>
internal static partial class ClientApp
{
    private const string ConstraintName = "client-route";

    /// <summary>Route of the index.html fallback; the only route outside <see cref="ApiEndpoints.Base"/> and /health.</summary>
    public const string FallbackRoute = $"{{*path:nonfile:{ConstraintName}}}";

    private const string IndexFile = "index.html";

    extension(WebApplicationBuilder builder)
    {
        public void AddClientApp() =>
            builder.Services.Configure<RouteOptions>(o =>
                o.SetParameterPolicy<ClientRouteConstraint>(ConstraintName)
            );
    }

    extension(WebApplication app)
    {
        /// <summary>Before authentication: the client's files are public, the API behind them is not.</summary>
        public void UseClientAppFiles()
        {
            app.UseDefaultFiles();
            app.UseStaticFiles(Files);
        }

        /// <summary>Every other GET is the client's route: index.html, and the client router takes it from there.</summary>
        public void MapClientApp() =>
            app.MapFallbackToFile(FallbackRoute, IndexFile, Files)
                .WithMetadata(new HttpMethodMetadata([HttpMethods.Get, HttpMethods.Head]))
                .AllowAnonymous()
                .ExcludeFromDescription();
    }

    private static readonly StaticFileOptions Files = new()
    {
        OnPrepareResponse = context =>
        {
            var name = context.File.Name;
            // index.html names the hashed bundles of the current release: never serve a stale copy after a deploy.
            if (name == IndexFile)
                context.Context.Response.Headers.CacheControl = "no-cache";
            // Bundles (main-ABCD1234.js, chunk-7BW3Wg2l.js) change name with every build, so the browser may keep them.
            else if (HashedBundle().IsMatch(name))
                context.Context.Response.Headers.CacheControl =
                    "public, max-age=31536000, immutable";
        },
    };

    [GeneratedRegex(@"^(main|polyfills|styles|chunk)-[A-Za-z0-9_]{8}\.(js|css)$")]
    private static partial Regex HashedBundle();

    /// <summary>
    /// Paths the API owns never fall back to index.html: an unknown /api/... stays a 404, not a 200 with HTML.
    /// The catch-all value has no leading slash.
    /// </summary>
    private sealed class ClientRouteConstraint()
        : RegexRouteConstraint("^(?!(api|health|openapi|docs)(/|$))");
}
