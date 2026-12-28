using System.Text.RegularExpressions;
using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Catalog;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed partial class CatalogOptionService(
    ICatalogOptionRepository optionRepository,
    IOrganizationAccessGuard accessGuard,
    IAuditService auditService,
    IUnitOfWork unitOfWork,
    IClock clock) : ICatalogOptionService
{
    public async Task<Result<IReadOnlyList<CatalogOptionDto>>> ListPlatformOptionsAsync(
        string? group,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(group) && !CatalogOptionGroups.All.Contains(group.Trim()))
        {
            return Result<IReadOnlyList<CatalogOptionDto>>.Failure(
                AppError.Validation("invalid_option_group", "Unknown catalog option group."));
        }

        var items = await optionRepository.ListPlatformAsync(group, includeInactive, cancellationToken);
        return Result<IReadOnlyList<CatalogOptionDto>>.Success(items.Select(ToDto).ToArray());
    }

    public async Task<Result<CatalogOptionDto>> CreatePlatformOptionAsync(
        Guid actorUserId,
        CreateCatalogOptionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var group = request.Group?.Trim().ToLowerInvariant() ?? string.Empty;
        if (!CatalogOptionGroups.All.Contains(group))
        {
            return Result<CatalogOptionDto>.Failure(
                AppError.Validation("invalid_option_group", "Unknown catalog option group."));
        }

        if (string.IsNullOrWhiteSpace(request.NameEn) || string.IsNullOrWhiteSpace(request.NameMy))
        {
            return Result<CatalogOptionDto>.Failure(
                AppError.Validation("missing_names", "Both English and Myanmar names are required."));
        }

        var code = NormalizeCode(string.IsNullOrWhiteSpace(request.Code) ? request.NameEn : request.Code);
        if (string.IsNullOrWhiteSpace(code))
        {
            return Result<CatalogOptionDto>.Failure(
                AppError.Validation("invalid_code", "A valid option code is required."));
        }

        if (await optionRepository.ExistsAsync(group, code, organizationId: null, cancellationToken: cancellationToken))
        {
            return Result<CatalogOptionDto>.Failure(
                AppError.Conflict("duplicate_option_code", $"Option code '{code}' already exists in '{group}'."));
        }

        var option = new CatalogOption
        {
            Id = Guid.NewGuid(),
            Group = group,
            SubGroup = string.IsNullOrWhiteSpace(request.SubGroup) ? null : request.SubGroup.Trim().ToLowerInvariant(),
            Code = code,
            NameEn = request.NameEn.Trim(),
            NameMy = request.NameMy.Trim(),
            OrganizationId = null,
            SortOrder = request.SortOrder,
            IsActive = request.IsActive,
            CreatedAt = clock.UtcNow
        };

        optionRepository.Add(option);
        auditService.Record(actorUserId, "catalog_option.created", "CatalogOption", option.Id.ToString("D"), details: new { option.Group, option.Code });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<CatalogOptionDto>.Success(ToDto(option));
    }

    public async Task<Result<MutationResultDto>> UpdatePlatformOptionAsync(
        Guid actorUserId,
        Guid id,
        UpdateCatalogOptionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var option = await optionRepository.GetByIdAsync(id, cancellationToken);
        if (option is null || option.OrganizationId is not null)
        {
            return Result<MutationResultDto>.Failure(
                AppError.NotFound("option_not_found", "Catalog option was not found."));
        }

        if (ConcurrencyGuard.Check(option, request.ExpectedVersion) is { } conflict)
        {
            return Result<MutationResultDto>.Failure(conflict);
        }

        if (string.IsNullOrWhiteSpace(request.NameEn) || string.IsNullOrWhiteSpace(request.NameMy))
        {
            return Result<MutationResultDto>.Failure(
                AppError.Validation("missing_names", "Both English and Myanmar names are required."));
        }

        option.SubGroup = string.IsNullOrWhiteSpace(request.SubGroup) ? null : request.SubGroup.Trim().ToLowerInvariant();
        option.NameEn = request.NameEn.Trim();
        option.NameMy = request.NameMy.Trim();
        option.SortOrder = request.SortOrder;
        option.IsActive = request.IsActive;

        optionRepository.Update(option);
        auditService.Record(actorUserId, "catalog_option.updated", "CatalogOption", option.Id.ToString("D"), details: new { option.Group, option.Code, option.IsActive });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MutationResultDto>.Success(new MutationResultDto(option.Id, option.IsActive ? "Active" : "Inactive", option.Version));
    }

    public async Task<Result> DeletePlatformOptionAsync(
        Guid actorUserId,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var option = await optionRepository.GetByIdAsync(id, cancellationToken);
        if (option is null || option.OrganizationId is not null)
        {
            return Result.Failure(AppError.NotFound("option_not_found", "Catalog option was not found."));
        }

        optionRepository.Remove(option);
        auditService.Record(actorUserId, "catalog_option.deleted", "CatalogOption", option.Id.ToString("D"), details: new { option.Group, option.Code });
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result<IReadOnlyList<CatalogOptionDto>>> ListForOrganizationAsync(
        Guid userId,
        Guid organizationId,
        string? group,
        CancellationToken cancellationToken = default)
    {
        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<IReadOnlyList<CatalogOptionDto>>.Failure(access.Error!.Value);
        }

        if (!string.IsNullOrWhiteSpace(group) && !CatalogOptionGroups.All.Contains(group.Trim()))
        {
            return Result<IReadOnlyList<CatalogOptionDto>>.Failure(
                AppError.Validation("invalid_option_group", "Unknown catalog option group."));
        }

        var items = await optionRepository.ListForOrganizationAsync(organizationId, group, cancellationToken);
        return Result<IReadOnlyList<CatalogOptionDto>>.Success(items.Select(ToDto).ToArray());
    }

    public async Task<Result<CatalogOptionDto>> CreateProviderOptionAsync(
        Guid userId,
        Guid organizationId,
        CreateProviderCatalogOptionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var access = await accessGuard.AuthorizeAsync(
            userId,
            organizationId,
            StakeholderCategory.Accommodation,
            OrganizationPermissions.CatalogEdit,
            cancellationToken: cancellationToken);

        if (access.IsFailure)
        {
            return Result<CatalogOptionDto>.Failure(access.Error!.Value);
        }

        var group = request.Group?.Trim().ToLowerInvariant() ?? string.Empty;
        if (!CatalogOptionGroups.ProviderCustomizable.Contains(group))
        {
            return Result<CatalogOptionDto>.Failure(
                AppError.Validation("group_not_customizable", "Only bed_type and room_category can be added by providers."));
        }

        if (string.IsNullOrWhiteSpace(request.NameEn))
        {
            return Result<CatalogOptionDto>.Failure(
                AppError.Validation("missing_name", "English name is required."));
        }

        var nameEn = request.NameEn.Trim();
        var nameMy = string.IsNullOrWhiteSpace(request.NameMy) ? nameEn : request.NameMy.Trim();
        var code = NormalizeCode(nameEn);

        if (string.IsNullOrWhiteSpace(code))
        {
            return Result<CatalogOptionDto>.Failure(
                AppError.Validation("invalid_code", "Name must contain letters or digits."));
        }

        if (await optionRepository.ExistsAsync(group, code, organizationId: null, cancellationToken: cancellationToken) ||
            await optionRepository.ExistsAsync(group, code, organizationId: organizationId, cancellationToken: cancellationToken))
        {
            return Result<CatalogOptionDto>.Failure(
                AppError.Conflict("duplicate_option", $"'{nameEn}' already exists."));
        }

        var option = new CatalogOption
        {
            Id = Guid.NewGuid(),
            Group = group,
            SubGroup = null,
            Code = code,
            NameEn = nameEn,
            NameMy = nameMy,
            OrganizationId = organizationId,
            SortOrder = 100,
            IsActive = true,
            CreatedAt = clock.UtcNow
        };

        optionRepository.Add(option);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<CatalogOptionDto>.Success(ToDto(option));
    }

    private static CatalogOptionDto ToDto(CatalogOption option) => new(
        Id: option.Id,
        Group: option.Group,
        SubGroup: option.SubGroup,
        Code: option.Code,
        NameEn: option.NameEn,
        NameMy: option.NameMy,
        OrganizationId: option.OrganizationId,
        SortOrder: option.SortOrder,
        IsActive: option.IsActive,
        Version: option.Version);

    private static string NormalizeCode(string raw)
    {
        var cleaned = NonAlnumRegex().Replace(raw.Trim().ToLowerInvariant(), "_").Trim('_');
        return cleaned.Length > 100 ? cleaned[..100] : cleaned;
    }

    [GeneratedRegex("[^a-z0-9]+", RegexOptions.Compiled)]
    private static partial Regex NonAlnumRegex();
}
