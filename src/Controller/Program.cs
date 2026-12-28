using Idtp.Controller.Extensions;
using Idtp.DBAccess;
using Idtp.Service;

DotEnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Host.AddSerilogLogging();

builder.Services
    .AddLocalizationAndCors(builder.Configuration)
    .AddApiRateLimiting()
    .AddSessionAuthAndPermissions()
    .AddApiControllersAndJson()
    .AddApiDocumentation()
    .AddServices()
    .AddDBAccess(builder.Configuration);

var app = builder.Build();

app.UseApiPipeline()
   .MapApiEndpoints();

await app.SeedInitialDataAsync();
await app.RunAsync();
