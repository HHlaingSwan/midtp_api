using Idtp.Entity.Common;

namespace Idtp.Service.Common.Interfaces;

public static class CacheNamespaces
{
    public const string Catalog = "catalog";
    public const string Geography = "geo";
}

public interface ICacheService
{
    Task<Result<T>> GetOrCreateSuccessAsync<T>(
        string cacheNamespace,
        string key,
        TimeSpan ttl,
        Func<CancellationToken, Task<Result<T>>> factory,
        CancellationToken cancellationToken = default);

    Task BumpNamespaceVersionAsync(
        string cacheNamespace,
        CancellationToken cancellationToken = default);
}
