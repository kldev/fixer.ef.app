using JetBrains.Annotations;

namespace K.Fixer.Api.Common.Handlers;

/// <summary>Marks a slice handler for <see cref="HandlerRegistration.AddHandlers"/>.</summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithInheritors)] // DI creates every handler.
internal interface IHandler;

internal static class HandlerRegistration
{
    extension(IServiceCollection services)
    {
        public void AddHandlers()
        {
            var handlers = typeof(Program)
                .Assembly.GetTypes()
                .Where(t =>
                    t.IsAssignableTo(typeof(IHandler))
                    && t is { IsInterface: false, IsAbstract: false }
                );

            // Scoped: handlers take AppDbContext, which is scoped.
            foreach (var handler in handlers)
                services.AddScoped(handler);
        }
    }
}
