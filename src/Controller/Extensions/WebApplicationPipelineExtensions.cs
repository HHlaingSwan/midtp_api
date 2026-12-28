using Idtp.Controller.OpenApi;
using Idtp.DBAccess.Seeding;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Serilog;

namespace Idtp.Controller.Extensions;

internal static class WebApplicationPipelineExtensions
{
    public static WebApplication UseApiPipeline(this WebApplication app)
    {
        app.UseForwardedHeaders();
        app.UseResponseCompression();
        app.UseExceptionHandler();
        app.UseSerilogRequestLogging();
        app.UseCors();

        app.UseAuthentication();
        app.UseRateLimiter();
        app.UseAuthorization();

        return app;
    }

    public static WebApplication MapApiEndpoints(this WebApplication app)
    {
        if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("ApiDocs:Enabled"))
        {
            app.MapOpenApi();
            app.MapGet("/docs", () => Results.Content(RedocPage.Html, "text/html; charset=utf-8"))
                .AllowAnonymous()
                .ExcludeFromDescription();
        }

        app.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = _ => false
        });

        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains("ready")
        });

        app.MapControllers();

        return app;
    }

    public static async Task SeedInitialDataAsync(this WebApplication app)
    {
        await CatalogOptionSeeder.SeedAsync(app.Services);
        await RbacSeeder.SeedAsync(app.Services);
        await SuperAdminSeeder.SeedIfConfiguredAsync(app.Services);
        await GeographySeeder.SeedIfEmptyAsync(app.Services);
    }
}
