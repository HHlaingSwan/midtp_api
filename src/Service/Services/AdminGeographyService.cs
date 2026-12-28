using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos;
using Idtp.Service.Dtos.Geography;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed class AdminGeographyService(
    IRegionRepository regionRepository,
    IAuditService auditService,
    ICacheService cacheService,
    ICurrentUser currentUser,
    IUnitOfWork unitOfWork,
    IClock clock) : IAdminGeographyService
{
    public async Task<Result<PagedResponse<AdminRegionDto>>> ListRegionsAsync(
        string? level,
        Guid? countryId,
        Guid? parentId,
        bool? isActive,
        string? search,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        RegionLevel? parsedLevel = null;
        if (!string.IsNullOrWhiteSpace(level))
        {
            if (!Enum.TryParse<RegionLevel>(level, ignoreCase: true, out var lvl))
            {
                return Result<PagedResponse<AdminRegionDto>>.Failure(
                    AppError.Validation("invalid_region_level", "Level must be Country, StateRegion, District, or Township."));
            }
            parsedLevel = lvl;
        }

        var (items, totalCount) = await regionRepository.ListAdminAsync(
            parsedLevel,
            countryId,
            parentId,
            isActive,
            search?.Trim(),
            pagination.Offset,
            pagination.PageSize,
            cancellationToken);

        var dtos = items.Select(r => r.ToAdminDto()).ToArray();
        return Result<PagedResponse<AdminRegionDto>>.Success(
            new PagedResponse<AdminRegionDto>(dtos, totalCount, pagination.Page, pagination.PageSize));
    }

    public async Task<Result<AdminRegionDto>> GetRegionByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var region = await regionRepository.GetByIdAsync(id, cancellationToken);
        return region is null
            ? Result<AdminRegionDto>.Failure(AppError.NotFound("region_not_found", "Region was not found."))
            : Result<AdminRegionDto>.Success(region.ToAdminDto());
    }

    public async Task<Result<MutationResultDto>> CreateRegionAsync(
        CreateRegionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!Enum.TryParse<RegionLevel>(request.Level, ignoreCase: true, out var level))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("invalid_region_level", "Level must be Country, StateRegion, District, or Township."));
        }

        var codeValidation = NormalizeCode(request.Code);
        if (codeValidation.IsFailure)
        {
            return Result<MutationResultDto>.Failure(codeValidation.Error!.Value);
        }

        if (string.IsNullOrWhiteSpace(request.NameEn) || string.IsNullOrWhiteSpace(request.NameMy))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("missing_names", "Both English (name_en) and Myanmar (name_my) names are required."));
        }

        var code = codeValidation.Value!;
        if (await regionRepository.CodeExistsAsync(code, cancellationToken: cancellationToken))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Conflict("region_code_exists", $"A region with code '{code}' already exists."));
        }

        var hierarchyCheck = await ValidateParentHierarchyAsync(null, level, request.ParentId, cancellationToken);
        if (hierarchyCheck.IsFailure)
        {
            return Result<MutationResultDto>.Failure(hierarchyCheck.Error!.Value);
        }

        var region = new Region
        {
            Id = Guid.NewGuid(),
            Code = code,
            Level = level,
            ParentId = request.ParentId,
            CountryId = hierarchyCheck.Value,
            NameEn = request.NameEn.Trim(),
            NameMy = request.NameMy.Trim(),
            IsActive = request.IsActive,
            SortOrder = request.SortOrder,
            CreatedAt = clock.UtcNow
        };

        regionRepository.Add(region);
        auditService.Record(currentUser.UserId, "geography.region_created", "Region", region.Id.ToString("D"), details: new { region.Code, Level = region.Level.ToString(), region.NameEn });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        regionRepository.InvalidateCache();
        await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Geography, cancellationToken);

        return Result<MutationResultDto>.Success(
            new MutationResultDto(region.Id, region.IsActive ? "Active" : "Inactive", region.Version));
    }

    public async Task<Result<MutationResultDto>> UpdateRegionAsync(
        Guid id,
        UpdateRegionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var region = await regionRepository.GetByIdAsync(id, cancellationToken);
        if (region is null)
        {
            return Result<MutationResultDto>.Failure(
                AppError.NotFound("region_not_found", "Region was not found."));
        }

        if (ConcurrencyGuard.Check(region, request.ExpectedVersion) is { } conflict)
        {
            return Result<MutationResultDto>.Failure(conflict);
        }

        var codeValidation = NormalizeCode(request.Code);
        if (codeValidation.IsFailure)
        {
            return Result<MutationResultDto>.Failure(codeValidation.Error!.Value);
        }

        if (string.IsNullOrWhiteSpace(request.NameEn) || string.IsNullOrWhiteSpace(request.NameMy))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("missing_names", "Both English (name_en) and Myanmar (name_my) names are required."));
        }

        var code = codeValidation.Value!;
        if (await regionRepository.CodeExistsAsync(code, excludeId: id, cancellationToken: cancellationToken))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Conflict("region_code_exists", $"Another region with code '{code}' already exists."));
        }

        var hierarchyCheck = await ValidateParentHierarchyAsync(id, region.Level, request.ParentId, cancellationToken);
        if (hierarchyCheck.IsFailure)
        {
            return Result<MutationResultDto>.Failure(hierarchyCheck.Error!.Value);
        }

        region.Code = code;
        region.ParentId = request.ParentId;
        region.CountryId = hierarchyCheck.Value;
        region.NameEn = request.NameEn.Trim();
        region.NameMy = request.NameMy.Trim();
        region.IsActive = request.IsActive;
        region.SortOrder = request.SortOrder;

        regionRepository.Update(region);
        auditService.Record(currentUser.UserId, "geography.region_updated", "Region", region.Id.ToString("D"), details: new { region.Code, region.IsActive, region.NameEn });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        regionRepository.InvalidateCache();
        await cacheService.BumpNamespaceVersionAsync(CacheNamespaces.Geography, cancellationToken);

        return Result<MutationResultDto>.Success(
            new MutationResultDto(region.Id, region.IsActive ? "Active" : "Inactive", region.Version));
    }

    private async Task<Result<Guid?>> ValidateParentHierarchyAsync(
        Guid? selfId,
        RegionLevel level,
        Guid? parentId,
        CancellationToken cancellationToken)
    {
        if (level == RegionLevel.Country)
        {
            return parentId.HasValue
                ? Result<Guid?>.Failure(AppError.Validation("country_cannot_have_parent", "A Country cannot have a parent region."))
                : Result<Guid?>.Success(null);
        }

        if (!parentId.HasValue)
        {
            return Result<Guid?>.Failure(
                AppError.Validation("parent_required", $"A {level} must specify a valid parent_id."));
        }

        if (selfId.HasValue && selfId.Value == parentId.Value)
        {
            return Result<Guid?>.Failure(
                AppError.Validation("self_parent_invalid", "A region cannot be its own parent."));
        }

        var parent = await regionRepository.GetByIdAsync(parentId.Value, cancellationToken);
        if (parent is null)
        {
            return Result<Guid?>.Failure(
                AppError.Validation("parent_not_found", "Specified parent region does not exist."));
        }

        var validParentLevel = level switch
        {
            RegionLevel.StateRegion => parent.Level == RegionLevel.Country,
            RegionLevel.District => parent.Level == RegionLevel.StateRegion,
            RegionLevel.Township => parent.Level is RegionLevel.StateRegion or RegionLevel.District,
            _ => false
        };

        if (!validParentLevel)
        {
            return Result<Guid?>.Failure(
                AppError.Validation("invalid_parent_level", $"A {level} cannot be placed under a {parent.Level}."));
        }

        var countryId = parent.Level == RegionLevel.Country ? parent.Id : parent.CountryId;
        return Result<Guid?>.Success(countryId);
    }

    private static Result<string> NormalizeCode(string? rawCode)
    {
        if (string.IsNullOrWhiteSpace(rawCode))
        {
            return Result<string>.Failure(AppError.Validation("missing_code", "Region code is required."));
        }

        var normalized = rawCode.Trim().ToUpperInvariant();
        if (normalized.Length > 64)
        {
            return Result<string>.Failure(AppError.Validation("code_too_long", "Region code cannot exceed 64 characters."));
        }

        return Result<string>.Success(normalized);
    }
}
