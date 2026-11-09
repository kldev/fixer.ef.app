using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

namespace K.Fixer.Api.Common.OpenApi;

internal static class ApiDocumentation
{
    private const string BearerScheme = "Bearer";

    public static IServiceCollection AddApiDocumentation(this IServiceCollection services) =>
        services.AddOpenApi(
            "v1",
            options =>
            {
                // Slice types are nested (Login.Request): name the schema after the slice, or every
                // slice's Request collapses into one "Request" schema - generic arguments included, or
                // PageResponse<GetAssignedRequests.Response> and PageResponse<GetCompanyRequests.Response>
                // share one "PageResponseOfResponse" and one of the operations documents the other's items.
                options.CreateSchemaReferenceId = type =>
                    OpenApiOptions.CreateDefaultSchemaReferenceId(type) is null
                        ? null
                        : SchemaId(type.Type);

                options.AddDocumentTransformer(
                    (document, _, _) =>
                    {
                        document.Info.Title = "WeFix API";
                        document.Info.Version = "v1";
                        document.Info.Description = """
                            Maintenance requests for residential buildings. Residents report problems in the building
                            they live in, company admins assign technicians and review the work, technicians carry it
                            out. The platform admin registers companies and their buildings.

                            Sign in with POST /api/v1/auth/login and send the token as `Authorization: Bearer <token>`.
                            Errors are RFC 9457 problem details; refusals by a business rule are 409 with a stable `code`.
                            """;

                        document.Components ??= new OpenApiComponents();
                        document.Components.SecuritySchemes ??=
                            new Dictionary<string, IOpenApiSecurityScheme>();
                        document.Components.SecuritySchemes[BearerScheme] =
                            new OpenApiSecurityScheme
                            {
                                Type = SecuritySchemeType.Http,
                                Scheme = "bearer",
                                BearerFormat = "JWT",
                                Description = "Access token from POST /api/v1/auth/login.",
                            };

                        // Only tags some operation uses, in the order ApiTags lists them.
                        var used = document
                            .Paths.Values.SelectMany(p => p.Operations?.Values.AsEnumerable() ?? [])
                            .SelectMany(o => o.Tags?.AsEnumerable() ?? [])
                            .Select(t => t.Name)
                            .ToHashSet();
                        document.Tags = new HashSet<OpenApiTag>(
                            ApiTags
                                .All.Where(t => used.Contains(t.Name))
                                .Select(t => new OpenApiTag
                                {
                                    Name = t.Name,
                                    Description = t.Description,
                                })
                        );
                        return Task.CompletedTask;
                    }
                );

                // The document must not claim that a public endpoint needs a token.
                options.AddOperationTransformer(
                    (operation, context, _) =>
                    {
                        var anonymous = context
                            .Description.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>()
                            .Any();
                        if (!anonymous)
                        {
                            operation.Security ??= [];
                            operation.Security.Add(
                                new OpenApiSecurityRequirement
                                {
                                    [
                                        new OpenApiSecuritySchemeReference(
                                            BearerScheme,
                                            context.Document
                                        )
                                    ] = [],
                                }
                            );
                        }

                        return Task.CompletedTask;
                    }
                );
            }
        );

    private static string SchemaId(Type type) =>
        type switch
        {
            _ when Nullable.GetUnderlyingType(type) is { } value => SchemaId(value),
            { IsGenericType: true } => type.Name[..type.Name.IndexOf('`')]
                + "Of"
                + string.Concat(type.GetGenericArguments().Select(SchemaId)),
            { IsNested: true, DeclaringType: { } slice } => slice.Name + type.Name,
            _ => type.Name,
        };

    /// <summary>The document and Scalar only in Development or with ScalarVisible=true: an open document describes the whole API.</summary>
    public static WebApplication MapApiDocumentation(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment() && !app.Configuration.GetValue<bool>("ScalarVisible"))
            return app;

        app.MapOpenApi().AllowAnonymous();
        app.MapScalarApiReference("/docs", o => o.WithTitle("WeFix API")).AllowAnonymous();
        return app;
    }
}
