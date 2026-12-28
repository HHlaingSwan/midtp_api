using Idtp.Entity.Common;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Catalog;

namespace Idtp.Service.Interfaces.Services;

public interface ICatalogOptionService
{
    Task<Result<IReadOnlyList<CatalogOptionDto>>> ListPlatformOptionsAsync(
        string? group,
        bool includeInactive,
        CancellationToken cancellationToken = default);

    Task<Result<CatalogOptionDto>> CreatePlatformOptionAsync(
        Guid actorUserId,
        CreateCatalogOptionRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<MutationResultDto>> UpdatePlatformOptionAsync(
        Guid actorUserId,
        Guid id,
        UpdateCatalogOptionRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> DeletePlatformOptionAsync(
        Guid actorUserId,
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<CatalogOptionDto>>> ListForOrganizationAsync(
        Guid userId,
        Guid organizationId,
        string? group,
        CancellationToken cancellationToken = default);

    Task<Result<CatalogOptionDto>> CreateProviderOptionAsync(
        Guid userId,
        Guid organizationId,
        CreateProviderCatalogOptionRequest request,
        CancellationToken cancellationToken = default);
}
