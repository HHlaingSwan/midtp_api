using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Service.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Idtp.DBAccess.Repositories;

internal sealed class NationalityRepository(
    AppDbContext dbContext,
    IMemoryCache memoryCache) : INationalityRepository
{
    private const string ActiveNationalitiesCacheKey = "geography:active_nationalities";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(1);

    public async Task<IReadOnlyList<Nationality>> GetAllActiveCachedAsync(CancellationToken cancellationToken = default)
    {
        if (memoryCache.TryGetValue(ActiveNationalitiesCacheKey, out IReadOnlyList<Nationality>? cached) && cached is not null)
        {
            return cached;
        }

        var items = await dbContext.Nationalities
            .Where(n => n.IsActive)
            .OrderBy(n => n.NameEn)
            .ToListAsync(cancellationToken);

        memoryCache.Set(ActiveNationalitiesCacheKey, (IReadOnlyList<Nationality>)items, CacheDuration);
        return items;
    }

    public async Task<bool> ExistsActiveAsync(string countryCode, CancellationToken cancellationToken = default)
    {
        var active = await GetAllActiveCachedAsync(cancellationToken);
        return active.Any(n => string.Equals(n.CountryCode, countryCode, StringComparison.OrdinalIgnoreCase));
    }
}
