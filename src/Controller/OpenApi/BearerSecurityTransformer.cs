using Idtp.Controller.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Idtp.Controller.OpenApi;

public sealed class BearerSecurityDocumentTransformer : IOpenApiDocumentTransformer
{
    public const string SchemeId = "Bearer";

    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(document);

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[SchemeId] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            Description = "Access token returned by POST /api/v1/auth/login or /api/v1/auth/google, passed as Authorization: Bearer <access_token>."
        };

        return Task.CompletedTask;
    }
}

public sealed class BearerSecurityOperationTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(context);

        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        var hasAuthorize = metadata.OfType<IAuthorizeData>().Any();
        var allowAnonymous = metadata.OfType<IAllowAnonymous>().Any();

        if (hasAuthorize && !allowAnonymous)
        {
            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(BearerSecurityDocumentTransformer.SchemeId, context.Document)] = []
            });
        }

        return Task.CompletedTask;
    }
}

public sealed class IdempotencyHeaderOperationTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(context);

        var httpMethod = context.Description.HttpMethod;
        if (string.IsNullOrWhiteSpace(httpMethod) ||
            HttpMethods.IsGet(httpMethod) ||
            HttpMethods.IsHead(httpMethod) ||
            HttpMethods.IsOptions(httpMethod))
        {
            return Task.CompletedTask;
        }

        var attributes = context.Description.ActionDescriptor.EndpointMetadata
            .OfType<IdempotentAttribute>()
            .ToArray();

        if (attributes.Length == 0)
        {
            return Task.CompletedTask;
        }

        var isRequired = attributes.Any(a => a.Required);
        operation.Parameters ??= [];

        if (operation.Parameters.Any(p => string.Equals(p.Name, IdempotentAttribute.HeaderName, StringComparison.OrdinalIgnoreCase)))
        {
            return Task.CompletedTask;
        }

        operation.Parameters.Add(new OpenApiParameter
        {
            Name = IdempotentAttribute.HeaderName,
            In = ParameterLocation.Header,
            Required = isRequired,
            Description = isRequired
                ? "Required unique key (e.g., UUID v4) guaranteeing at-most-once creation across retries for 24 hours."
                : "Optional unique key (e.g., UUID v4) enabling safe 24-hour response replay on retried write requests.",
            Schema = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                MaxLength = 128
            }
        });

        return Task.CompletedTask;
    }
}
