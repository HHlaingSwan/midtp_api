using Idtp.Entity.Common;
using Idtp.Service.Dtos.Catalog;

namespace Idtp.Service.Interfaces.Services;

public interface IProviderGuideService
{
    Task<Result<IReadOnlyList<GuideProfileDto>>> ListGuidesAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default);

    Task<Result<GuideProfileDto>> GetGuideAsync(
        Guid userId,
        Guid organizationId,
        Guid guideId,
        CancellationToken cancellationToken = default);

    Task<Result<GuideProfileDto>> CreateGuideAsync(
        Guid userId,
        Guid organizationId,
        WriteGuideProfileRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<GuideProfileDto>> UpdateGuideAsync(
        Guid userId,
        Guid organizationId,
        Guid guideId,
        WriteGuideProfileRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<GuideProfileDto>> SubmitGuideAsync(
        Guid userId,
        Guid organizationId,
        Guid guideId,
        CancellationToken cancellationToken = default);

    Task<Result<GuideProfileDto>> WithdrawGuideAsync(
        Guid userId,
        Guid organizationId,
        Guid guideId,
        CancellationToken cancellationToken = default);
}
