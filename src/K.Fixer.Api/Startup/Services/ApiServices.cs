using System.Text.Json.Serialization;
using K.Fixer.Api.Common.Errors;
using K.Fixer.Api.Common.Handlers;

namespace K.Fixer.Api.Startup.Services;

internal static class ApiServices
{
    extension(WebApplicationBuilder builder)
    {
        /// <summary>What every operation relies on: the clock, the handlers, validation, errors and JSON.</summary>
        public void AddApi()
        {
            builder.Services.AddSingleton(TimeProvider.System);
            builder.Services.AddHandlers();
            builder.Services.AddValidation();

            builder.Services.AddProblemDetails();
            builder.Services.AddExceptionHandler<ApiExceptionHandler>();
            // A value that does not parse (?sort=Nope) is a 400 everywhere: Development throws by default, and the
            // exception handler then answers 500.
            builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);

            builder.Services.ConfigureHttpJsonOptions(o =>
            {
                o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
                // Numbers are numbers: the web defaults also accept "5", and the document then types every int as
                // integer-or-string, which the web client would carry over as number | string.
                o.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
            });
        }
    }
}
