using System.Globalization;
using System.Text.Json;
using Idtp.Entity.Common;
using Idtp.Service.Common.Interfaces;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Idtp.DBAccess.Caching;

internal sealed class RedisCacheService(
    IDistributedCache distributedCache,
    IMemoryCache memoryCache,
    IClock clock,
    ILogger<RedisCacheService> logger) : ICacheService
{
    private static readonly TimeSpan L1VersionDuration = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan L1PayloadMaxDuration = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan VersionKeyTtl = TimeSpan.FromDays(30);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<Result<T>> GetOrCreateSuccessAsync<T>(
        string cacheNamespace,
        string key,
        TimeSpan ttl,
        Func<CancellationToken, Task<Result<T>>> factory,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheNamespace);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(factory);

        var version = await GetNamespaceVersionAsync(cacheNamespace, cancellationToken);
        var fullKey = $"midtp:{cacheNamespace}:v{version}:{key}";

        if (memoryCache.TryGetValue(fullKey, out T? l1Value) && l1Value is not null)
        {
            return Result<T>.Success(l1Value);
        }

        try
        {
            var rawJson = await distributedCache.GetStringAsync(fullKey, cancellationToken);
            if (!string.IsNullOrEmpty(rawJson))
            {
                var deserialized = JsonSerializer.Deserialize<T>(rawJson, JsonOptions);
                if (deserialized is not null)
                {
                    SetL1(fullKey, deserialized, ttl);
                    return Result<T>.Success(deserialized);
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis GET degraded for key {CacheKey}; falling back to database.", fullKey);
        }

        var result = await factory(cancellationToken);
        if (result.IsFailure || result.Value is null)
        {
            return result;
        }

        SetL1(fullKey, result.Value, ttl);

        try
        {
            var payload = JsonSerializer.Serialize(result.Value, JsonOptions);
            await distributedCache.SetStringAsync(
                fullKey,
                payload,
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ttl },
                cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis SET degraded for key {CacheKey}; continuing with L1 cache.", fullKey);
        }

        return result;
    }

    public async Task BumpNamespaceVersionAsync(
        string cacheNamespace,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheNamespace);

        var versionKey = GetVersionKey(cacheNamespace);
        var nextVersion = clock.UtcNow.UtcTicks.ToString(CultureInfo.InvariantCulture);

        memoryCache.Set(versionKey, nextVersion, L1VersionDuration);

        try
        {
            await distributedCache.SetStringAsync(
                versionKey,
                nextVersion,
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = VersionKeyTtl },
                cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis version bump degraded for namespace {CacheNamespace}; L1 updated.", cacheNamespace);
        }
    }

    private async Task<string> GetNamespaceVersionAsync(string cacheNamespace, CancellationToken ct)
    {
        var versionKey = GetVersionKey(cacheNamespace);
        if (memoryCache.TryGetValue(versionKey, out string? cachedVer) && !string.IsNullOrEmpty(cachedVer))
        {
            return cachedVer;
        }

        try
        {
            var remoteVer = await distributedCache.GetStringAsync(versionKey, ct);
            if (!string.IsNullOrEmpty(remoteVer))
            {
                memoryCache.Set(versionKey, remoteVer, L1VersionDuration);
                return remoteVer;
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis version read degraded for namespace {CacheNamespace}; using default.", cacheNamespace);
        }

        const string initial = "1";
        memoryCache.Set(versionKey, initial, L1VersionDuration);
        return initial;
    }

    private void SetL1<T>(string fullKey, T value, TimeSpan requestedTtl)
    {
        var l1Ttl = requestedTtl < L1PayloadMaxDuration ? requestedTtl : L1PayloadMaxDuration;
        memoryCache.Set(fullKey, value, l1Ttl);
    }

    private static string GetVersionKey(string cacheNamespace) => $"midtp:ver:{cacheNamespace}";
}
