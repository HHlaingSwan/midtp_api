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

        document.Info.Title = "MIDTP Platform API";
        document.Info.Version = "v1";
        document.Info.Description =
            "Read-only OpenAPI specification for the Integrated Digital Tourism Platform. " +
            "Import `/openapi/v1.json` directly into Bruno or Postman to execute and test requests.";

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

public sealed class ApiResponseEnvelopeOperationTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(operation);
        if (operation.Responses is null)
        {
            return Task.CompletedTask;
        }

        if (operation.Responses.TryGetValue("204", out var noContentResponse))
        {
            operation.Responses.Remove("204");
            if (!operation.Responses.ContainsKey("200"))
            {
                operation.Responses["200"] = new OpenApiResponse
                {
                    Description = string.IsNullOrWhiteSpace(noContentResponse.Description) ? "OK" : noContentResponse.Description,
                    Content = new Dictionary<string, OpenApiMediaType>
                    {
                        ["application/json"] = new()
                        {
                            Schema = BuildEnvelopeSchema(dataSchema: null, isSuccess: true)
                        }
                    }
                };
            }
        }

        foreach (var statusCode in operation.Responses.Keys.ToArray())
        {
            var response = operation.Responses[statusCode];
            if (response.Content is null || response.Content.Count == 0)
            {
                if (statusCode.StartsWith('4') || statusCode.StartsWith('5'))
                {
                    operation.Responses[statusCode] = new OpenApiResponse
                    {
                        Description = response.Description,
                        Content = new Dictionary<string, OpenApiMediaType>
                        {
                            ["application/json"] = new()
                            {
                                Schema = BuildEnvelopeSchema(dataSchema: null, isSuccess: false)
                            }
                        }
                    };
                }

                continue;
            }

            if (response.Content.ContainsKey("text/csv") ||
                response.Content.ContainsKey("application/octet-stream"))
            {
                continue;
            }

            var isSuccess = statusCode.StartsWith('2');
            if (!isSuccess)
            {
                response.Content.Clear();
                response.Content["application/json"] = new OpenApiMediaType
                {
                    Schema = BuildEnvelopeSchema(dataSchema: null, isSuccess: false)
                };
                continue;
            }

            if (response.Content.TryGetValue("application/json", out var jsonMedia))
            {
                var existing = jsonMedia.Schema;
                if (existing is OpenApiSchema obj &&
                    obj.Properties is not null &&
                    obj.Properties.ContainsKey("success") &&
                    obj.Properties.ContainsKey("message") &&
                    obj.Properties.ContainsKey("data"))
                {
                    continue;
                }

                jsonMedia.Schema = BuildEnvelopeSchema(existing, isSuccess: true);
            }
        }

        return Task.CompletedTask;
    }

    private static OpenApiSchema BuildEnvelopeSchema(IOpenApiSchema? dataSchema, bool isSuccess) =>
        new()
        {
            Type = JsonSchemaType.Object,
            Required = new HashSet<string> { "success", "message", "data" },
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["success"] = new OpenApiSchema
                {
                    Type = JsonSchemaType.Boolean,
                    Description = isSuccess
                        ? "True when the request succeeded."
                        : "False when the request failed."
                },
                ["message"] = new OpenApiSchema
                {
                    Type = JsonSchemaType.String,
                    Description = isSuccess
                        ? "User-facing confirmation message from the server."
                        : "Clear, user-understandable error message from validation, business rules, or database checks."
                },
                ["data"] = dataSchema ?? new OpenApiSchema
                {
                    Type = JsonSchemaType.Null,
                    Description = "Null when no payload is returned or when an error occurs."
                }
            }
        };
}
