using JetBrains.Annotations;

namespace K.Fixer.Api.Common.Endpoints;

/// <summary>One area of the API: route group, tag and authorization. Found by <see cref="EndpointGroupExtensions.MapEndpoints"/>.</summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithInheritors)] // MapEndpoints creates every group by reflection.
internal interface IEndpointGroup
{
    void Map(IEndpointRouteBuilder app);
}

internal static class EndpointGroupExtensions
{
    extension(WebApplication app)
    {
        public void MapEndpoints()
        {
            var groups = typeof(Program)
                .Assembly.GetTypes()
                .Where(t =>
                    t.IsAssignableTo(typeof(IEndpointGroup))
                    && t is { IsInterface: false, IsAbstract: false }
                )
                // Stable order: it decides the order of operations in the OpenAPI document.
                .OrderBy(t => t.FullName, StringComparer.Ordinal)
                .Select(Activator.CreateInstance)
                .Cast<IEndpointGroup>();

            foreach (var group in groups)
                group.Map(app);
        }
    }

    extension(RouteHandlerBuilder builder)
    {
        /// <summary>Error responses every authorized operation can give; rarer codes are declared on the operation.</summary>
        public RouteHandlerBuilder ProducesStandardErrors() =>
            builder
                .ProducesValidationProblem()
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status403Forbidden);

        /// <summary>A business rule refused the operation (<see cref="Domain.DomainException"/>).</summary>
        public RouteHandlerBuilder ProducesConflict() =>
            builder.ProducesProblem(StatusCodes.Status409Conflict);
    }
}
