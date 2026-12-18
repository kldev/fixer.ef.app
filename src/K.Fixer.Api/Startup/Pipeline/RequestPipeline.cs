using K.Fixer.Api.Common.ClientApp;

namespace K.Fixer.Api.Startup.Pipeline;

internal static class RequestPipeline
{
    extension(WebApplication app)
    {
        /// <summary>The middleware, in the order a request passes through it.</summary>
        public void UseRequestPipeline()
        {
            app.UseExceptionHandler();
            app.UseStatusCodePages();
            app.UseClientAppFiles();
            app.UseAuthentication();
            app.UseAuthorization();
        }
    }
}
