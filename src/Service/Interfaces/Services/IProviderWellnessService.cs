using Idtp.Entity.Common;
using Idtp.Service.Dtos.Catalog;

namespace Idtp.Service.Interfaces.Services;

public interface IProviderWellnessService
{
    Task<Result<IReadOnlyList<WellnessListingDto>>> ListAsync(Guid userId, Guid organizationId, CancellationToken ct = default);
    Task<Result<WellnessListingDto>> GetAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);
    Task<Result<WellnessListingDto>> CreateAsync(Guid userId, Guid organizationId, WriteWellnessListingRequest request, CancellationToken ct = default);
    Task<Result<WellnessListingDto>> UpdateAsync(Guid userId, Guid organizationId, Guid id, WriteWellnessListingRequest request, CancellationToken ct = default);
    Task<Result<WellnessListingDto>> SubmitAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);
    Task<Result<WellnessListingDto>> WithdrawAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);
}
