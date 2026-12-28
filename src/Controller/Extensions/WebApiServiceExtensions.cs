using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;
using Idtp.Controller.Middleware;
using Idtp.Controller.Models;
using Idtp.Controller.OpenApi;
using Idtp.Controller.Options;
using Idtp.Entity.ValueObjects;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.ResponseCompression;
using Serilog;

namespace Idtp.Controller.Extensions;

internal static class WebApiServiceExtensions
{
    public static ConfigureHostBuilder AddSerilogLogging(this ConfigureHostBuilder host)
    {
        host.UseSerilog((context, services, loggerConfig) =>
            loggerConfig
                .ReadFrom.Configuration(context.Configuration)
                .ReadFrom.Services(services)
                .Enrich.FromLogContext());

        return host;
    }

    public static IServiceCollection AddLocalizationAndCors(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddOptions<CorsSettings>()
            .BindConfiguration(CorsSettings.SectionName)
            .ValidateOnStart();

        var corsSettings = configuration
            .GetSection(CorsSettings.SectionName)
            .Get<CorsSettings>() ?? new CorsSettings();

        var localizationSettings = configuration
            .GetSection(LocalizationSettings.SectionName)
            .Get<LocalizationSettings>() ?? new LocalizationSettings();

        LocaleCode.ConfigureSupportedLocales(
            localizationSettings.ToSupportedLocales(),
            localizationSettings.DefaultLocale);

        services.AddCors(options =>
            options.AddDefaultPolicy(policy =>
            {
                var origins = corsSettings.AllowedOrigins
                    .Where(origin => !string.IsNullOrWhiteSpace(origin))
                    .ToArray();

                if (origins.Length > 0)
                {
                    policy.WithOrigins(origins)
                        .AllowAnyHeader()
                        .AllowAnyMethod();
                }
            }));

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });

        return services;
    }

    public static IServiceCollection AddApiControllersAndJson(this IServiceCollection services)
    {
        services.AddResponseCompression(options =>
        {
            options.EnableForHttps = true;
            options.Providers.Add<BrotliCompressionProvider>();
            options.Providers.Add<GzipCompressionProvider>();
        });
        services.Configure<BrotliCompressionProviderOptions>(options =>
            options.Level = CompressionLevel.Fastest);
        services.Configure<GzipCompressionProviderOptions>(options =>
            options.Level = CompressionLevel.Fastest);

        services
            .AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
                options.JsonSerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.SnakeCaseLower;
                options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
            })
            .ConfigureApiBehaviorOptions(options =>
            {
                options.InvalidModelStateResponseFactory = context =>
                {
                    var friendlyMessage = FriendlyMessageFormatter.FormatModelState(context.ModelState);
                    return new BadRequestObjectResult(ApiResponse.Fail(friendlyMessage));
                };
            });

        services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
            options.SerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.SnakeCaseLower;
            options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        });

        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = context =>
                context.ProblemDetails.Extensions["trace_id"] =
                    Activity.Current?.TraceId.ToHexString() ?? context.HttpContext.TraceIdentifier);

        services.AddExceptionHandler<GlobalExceptionHandler>();

        return services;
    }

    public static IServiceCollection AddApiDocumentation(this IServiceCollection services)
    {
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer<BearerSecurityDocumentTransformer>();
            options.AddOperationTransformer<BearerSecurityOperationTransformer>();
            options.AddOperationTransformer<IdempotencyHeaderOperationTransformer>();
            options.AddOperationTransformer<ApiResponseEnvelopeOperationTransformer>();
        });

        return services;
    }
}
