using Idtp.Entity.Common;
using Idtp.Service.Dtos.Catalog;

namespace Idtp.Service.Interfaces.Services;

public interface IProviderTourService
{
    Task<Result<TourOperatorProfileDto>> GetOperatorProfileAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default);

    Task<Result<TourOperatorProfileDto>> UpsertOperatorProfileAsync(
        Guid userId,
        Guid organizationId,
        WriteTourOperatorProfileRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<TourOperatorProfileDto>> SubmitOperatorProfileAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default);

    Task<Result<TourOperatorProfileDto>> WithdrawOperatorProfileAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<TourPackageDto>>> ListPackagesAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default);

    Task<Result<TourPackageDto>> GetPackageAsync(
        Guid userId,
        Guid organizationId,
        Guid packageId,
        CancellationToken cancellationToken = default);

    Task<Result<TourPackageDto>> CreatePackageAsync(
        Guid userId,
        Guid organizationId,
        WriteTourPackageRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<TourPackageDto>> UpdatePackageAsync(
        Guid userId,
        Guid organizationId,
        Guid packageId,
        WriteTourPackageRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<TourPackageDto>> SubmitPackageAsync(
        Guid userId,
        Guid organizationId,
        Guid packageId,
        CancellationToken cancellationToken = default);

    Task<Result<TourPackageDto>> PublishPackageAsync(
        Guid userId,
        Guid organizationId,
        Guid packageId,
        CancellationToken cancellationToken = default);

    Task<Result<TourPackageDto>> WithdrawPackageAsync(
        Guid userId,
        Guid organizationId,
        Guid packageId,
        CancellationToken cancellationToken = default);

    Task<Result> DeletePackageAsync(
        Guid userId,
        Guid organizationId,
        Guid packageId,
        CancellationToken cancellationToken = default);
}
