using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Idtp.DBAccess.Seeding;

public static partial class GeographySeeder
{
    public static async Task SeedIfEmptyAsync(
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);

        await using var scope = serviceProvider.CreateAsyncScope();
        var loggerFactory = scope.ServiceProvider.GetRequiredService<ILoggerFactory>();
        var logger = loggerFactory.CreateLogger("Idtp.DBAccess.Seeding.GeographySeeder");
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (!await dbContext.Database.CanConnectAsync(cancellationToken))
        {
            return;
        }

        var pending = await dbContext.Database.GetPendingMigrationsAsync(cancellationToken);
        if (pending.Any())
        {
            return;
        }

        var clock = scope.ServiceProvider.GetRequiredService<IClock>();
        var now = clock.UtcNow;

        if (!await dbContext.Nationalities.AnyAsync(cancellationToken))
        {
            var nationalities = LoadEmbeddedJson<List<NationalitySeedRow>>("Idtp.DBAccess.Seeding.Data.nationalities.json");
            if (nationalities is { Count: > 0 })
            {
                var nationalityEntities = nationalities
                    .Select(row => new Nationality
                    {
                        CountryCode = row.CountryCode.Trim().ToUpperInvariant(),
                        NameEn = row.NameEn.Trim(),
                        NameMy = string.IsNullOrWhiteSpace(row.NameMy) ? row.NameEn.Trim() : row.NameMy.Trim(),
                        IsActive = true
                    })
                    .ToArray();

                await using var tx = await dbContext.Database.BeginTransactionAsync(cancellationToken);
                dbContext.Nationalities.AddRange(nationalityEntities);
                await dbContext.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);
                LogNationalitiesSeeded(logger, nationalityEntities.Length);
            }
        }

        if (!await dbContext.Regions.AnyAsync(cancellationToken))
        {
            var data = LoadEmbeddedJson<MyanmarGeographySeed>("Idtp.DBAccess.Seeding.Data.myanmar-regions.json");
            if (data is not null)
            {
                var regionBatch = new List<Region>(400);
                var country = new Region
                {
                    Id = Guid.NewGuid(),
                    Code = data.Country.Code,
                    Level = RegionLevel.Country,
                    NameEn = data.Country.NameEn,
                    NameMy = data.Country.NameMy,
                    IsActive = true,
                    SortOrder = 1,
                    CreatedAt = now
                };
                regionBatch.Add(country);

                foreach (var sr in data.StatesRegions)
                {
                    var stateEntity = new Region
                    {
                        Id = Guid.NewGuid(),
                        Code = sr.Code,
                        Level = RegionLevel.StateRegion,
                        ParentId = country.Id,
                        CountryId = country.Id,
                        NameEn = sr.NameEn,
                        NameMy = sr.NameMy,
                        IsActive = true,
                        SortOrder = sr.SortOrder,
                        CreatedAt = now
                    };
                    regionBatch.Add(stateEntity);

                    var townshipSort = 1;
                    foreach (var tw in sr.Townships)
                    {
                        regionBatch.Add(new Region
                        {
                            Id = Guid.NewGuid(),
                            Code = tw.Code,
                            Level = RegionLevel.Township,
                            ParentId = stateEntity.Id,
                            CountryId = country.Id,
                            NameEn = tw.NameEn,
                            NameMy = tw.NameMy,
                            IsActive = true,
                            SortOrder = townshipSort++,
                            CreatedAt = now
                        });
                    }
                }

                await using var tx = await dbContext.Database.BeginTransactionAsync(cancellationToken);
                dbContext.Regions.AddRange(regionBatch);
                await dbContext.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);
                LogRegionsSeeded(logger, regionBatch.Count);
            }
        }
    }

    private static T? LoadEmbeddedJson<T>(string resourceName)
    {
        var assembly = typeof(GeographySeeder).GetTypeInfo().Assembly;
        using var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
        {
            return default;
        }

        return JsonSerializer.Deserialize<T>(stream);
    }

    [LoggerMessage(EventId = 1010, Level = LogLevel.Information, Message = "Seeded {Count} ISO nationalities.")]
    private static partial void LogNationalitiesSeeded(ILogger logger, int count);

    [LoggerMessage(EventId = 1011, Level = LogLevel.Information, Message = "Seeded {Count} Myanmar regions and townships.")]
    private static partial void LogRegionsSeeded(ILogger logger, int count);

    private sealed record NationalitySeedRow(
        [property: JsonPropertyName("country_code")] string CountryCode,
        [property: JsonPropertyName("name_en")] string NameEn,
        [property: JsonPropertyName("name_my")] string NameMy);

    private sealed record MyanmarGeographySeed(
        [property: JsonPropertyName("country")] RegionSeedNode Country,
        [property: JsonPropertyName("states_regions")] List<StateRegionSeedNode> StatesRegions);

    private sealed record RegionSeedNode(
        [property: JsonPropertyName("code")] string Code,
        [property: JsonPropertyName("name_en")] string NameEn,
        [property: JsonPropertyName("name_my")] string NameMy);

    private sealed record StateRegionSeedNode(
        [property: JsonPropertyName("code")] string Code,
        [property: JsonPropertyName("name_en")] string NameEn,
        [property: JsonPropertyName("name_my")] string NameMy,
        [property: JsonPropertyName("sort_order")] int SortOrder,
        [property: JsonPropertyName("townships")] List<RegionSeedNode> Townships);
}
