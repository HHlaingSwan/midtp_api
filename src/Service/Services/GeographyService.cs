using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Entity.ValueObjects;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Dtos;
using Idtp.Service.Dtos.Geography;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed class GeographyService(
    IRegionRepository regionRepository,
    INationalityRepository nationalityRepository,
    ICacheService cacheService) : IGeographyService
{
    private static readonly TimeSpan GeoCacheTtl = TimeSpan.FromMinutes(30);

    public async Task<Result<IReadOnlyList<RegionNodeDto>>> ListCountriesAsync(
        string? locale,
        CancellationToken cancellationToken = default)
    {
        if (!TryResolveLocale(locale, out var resolvedLocale))
        {
            return Result<IReadOnlyList<RegionNodeDto>>.Failure(InvalidLocaleError());
        }

        return await cacheService.GetOrCreateSuccessAsync<IReadOnlyList<RegionNodeDto>>(
            CacheNamespaces.Geography,
            $"countries:{resolvedLocale}",
            GeoCacheTtl,
            async ct =>
            {
                var active = await regionRepository.GetAllActiveCachedAsync(ct);
                IReadOnlyList<RegionNodeDto> countries = active
                    .Where(r => r.Level == RegionLevel.Country)
                    .OrderBy(r => r.SortOrder)
                    .ThenBy(r => r.NameEn, StringComparer.OrdinalIgnoreCase)
                    .Select(r => r.ToNodeDto(resolvedLocale))
                    .ToArray();

                return Result<IReadOnlyList<RegionNodeDto>>.Success(countries);
            },
            cancellationToken);
    }

    public async Task<Result<IReadOnlyList<RegionNodeDto>>> ListRegionsAsync(
        Guid? parentId,
        Guid? countryId,
        string? level,
        string? search,
        string? locale,
        CancellationToken cancellationToken = default)
    {
        if (!TryResolveLocale(locale, out var resolvedLocale))
        {
            return Result<IReadOnlyList<RegionNodeDto>>.Failure(InvalidLocaleError());
        }

        RegionLevel? parsedLevel = null;
        if (!string.IsNullOrWhiteSpace(level))
        {
            if (!Enum.TryParse<RegionLevel>(level, ignoreCase: true, out var lvl))
            {
                return Result<IReadOnlyList<RegionNodeDto>>.Failure(
                    AppError.Validation("invalid_region_level", "Level must be Country, StateRegion, District, or Township."));
            }
            parsedLevel = lvl;
        }

        var trimmedSearch = search?.Trim() ?? string.Empty;
        var cacheKey = $"regions:{parentId}:{countryId}:{parsedLevel}:{trimmedSearch.ToLowerInvariant()}:{resolvedLocale}";

        return await cacheService.GetOrCreateSuccessAsync<IReadOnlyList<RegionNodeDto>>(
            CacheNamespaces.Geography,
            cacheKey,
            GeoCacheTtl,
            async ct =>
            {
                var active = await regionRepository.GetAllActiveCachedAsync(ct);
                var query = active.AsEnumerable();

                if (parentId.HasValue)
                {
                    query = query.Where(r => r.ParentId == parentId.Value);
                }

                if (countryId.HasValue)
                {
                    query = query.Where(r => r.CountryId == countryId.Value || r.Id == countryId.Value);
                }

                if (parsedLevel.HasValue)
                {
                    query = query.Where(r => r.Level == parsedLevel.Value);
                }

                if (!string.IsNullOrWhiteSpace(trimmedSearch))
                {
                    query = query.Where(r =>
                        r.NameEn.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase) ||
                        r.NameMy.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase) ||
                        r.Code.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase));
                }

                IReadOnlyList<RegionNodeDto> results = query
                    .OrderBy(r => r.SortOrder)
                    .ThenBy(r => r.NameEn, StringComparer.OrdinalIgnoreCase)
                    .Select(r => r.ToNodeDto(resolvedLocale))
                    .ToArray();

                return Result<IReadOnlyList<RegionNodeDto>>.Success(results);
            },
            cancellationToken);
    }

    public async Task<Result<RegionDetailDto>> GetRegionDetailAsync(
        Guid id,
        string? locale,
        CancellationToken cancellationToken = default)
    {
        if (!TryResolveLocale(locale, out var resolvedLocale))
        {
            return Result<RegionDetailDto>.Failure(InvalidLocaleError());
        }

        var active = await regionRepository.GetAllActiveCachedAsync(cancellationToken);
        var byId = active.ToDictionary(r => r.Id);

        if (!byId.TryGetValue(id, out var target))
        {
            return Result<RegionDetailDto>.Failure(
                AppError.NotFound("region_not_found", "Active region was not found."));
        }

        var breadcrumb = new List<RegionBreadcrumbItemDto>(4);
        var visited = new HashSet<Guid>();
        Region? cursor = target;

        while (cursor is not null && visited.Add(cursor.Id))
        {
            breadcrumb.Add(new RegionBreadcrumbItemDto(
                cursor.Id,
                cursor.Code,
                cursor.Level.ToString(),
                cursor.GetLocalizedName(resolvedLocale)));

            cursor = cursor.ParentId.HasValue && byId.TryGetValue(cursor.ParentId.Value, out var parent)
                ? parent
                : null;
        }

        breadcrumb.Reverse();

        return Result<RegionDetailDto>.Success(new RegionDetailDto(
            Id: target.Id,
            Code: target.Code,
            Level: target.Level.ToString(),
            ParentId: target.ParentId,
            CountryId: target.CountryId,
            Name: target.GetLocalizedName(resolvedLocale),
            NameEn: target.NameEn,
            NameMy: target.NameMy,
            Breadcrumb: breadcrumb));
    }

    public async Task<Result<IReadOnlyList<RegionTreeNodeDto>>> GetActiveTreeAsync(
        Guid? countryId,
        string? locale,
        CancellationToken cancellationToken = default)
    {
        if (!TryResolveLocale(locale, out var resolvedLocale))
        {
            return Result<IReadOnlyList<RegionTreeNodeDto>>.Failure(InvalidLocaleError());
        }

        return await cacheService.GetOrCreateSuccessAsync<IReadOnlyList<RegionTreeNodeDto>>(
            CacheNamespaces.Geography,
            $"tree:{countryId}:{resolvedLocale}",
            GeoCacheTtl,
            async ct =>
            {
                var active = await regionRepository.GetAllActiveCachedAsync(ct);
                var childrenLookup = active
                    .Where(r => r.ParentId.HasValue)
                    .OrderBy(r => r.SortOrder)
                    .ThenBy(r => r.NameEn, StringComparer.OrdinalIgnoreCase)
                    .ToLookup(r => r.ParentId!.Value);

                IReadOnlyList<RegionTreeNodeDto> roots = active
                    .Where(r => r.Level == RegionLevel.Country && (!countryId.HasValue || r.Id == countryId.Value))
                    .OrderBy(r => r.SortOrder)
                    .ThenBy(r => r.NameEn, StringComparer.OrdinalIgnoreCase)
                    .Select(root => BuildTreeNode(root, childrenLookup, resolvedLocale, depth: 0))
                    .ToArray();

                return Result<IReadOnlyList<RegionTreeNodeDto>>.Success(roots);
            },
            cancellationToken);
    }

    public async Task<Result<IReadOnlyList<NationalityDto>>> ListNationalitiesAsync(
        string? locale,
        string? search,
        CancellationToken cancellationToken = default)
    {
        if (!TryResolveLocale(locale, out var resolvedLocale))
        {
            return Result<IReadOnlyList<NationalityDto>>.Failure(InvalidLocaleError());
        }

        var nationalities = await nationalityRepository.GetAllActiveCachedAsync(cancellationToken);
        var query = nationalities.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(n =>
                n.CountryCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                n.NameEn.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                n.NameMy.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var items = query
            .OrderBy(n => n.NameEn, StringComparer.OrdinalIgnoreCase)
            .Select(n => n.ToDto(resolvedLocale))
            .ToArray();

        return Result<IReadOnlyList<NationalityDto>>.Success(items);
    }

    private static RegionTreeNodeDto BuildTreeNode(
        Region current,
        ILookup<Guid, Region> childrenLookup,
        string locale,
        int depth)
    {
        var children = depth >= 4
            ? []
            : childrenLookup[current.Id]
                .Select(child => BuildTreeNode(child, childrenLookup, locale, depth + 1))
                .ToArray();

        return new RegionTreeNodeDto(
            Id: current.Id,
            Code: current.Code,
            Level: current.Level.ToString(),
            Name: current.GetLocalizedName(locale),
            NameEn: current.NameEn,
            NameMy: current.NameMy,
            Children: children);
    }

    private static bool TryResolveLocale(string? input, out string locale)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            locale = LocaleCode.Default.Value;
            return true;
        }

        if (LocaleCode.TryParse(input, out var parsed))
        {
            locale = parsed.Value;
            return true;
        }

        locale = string.Empty;
        return false;
    }

    private static AppError InvalidLocaleError() =>
        AppError.Validation("invalid_locale", LocaleCode.ValidationMessage);
}
