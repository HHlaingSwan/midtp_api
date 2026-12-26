using Idtp.Entity.Common;
using Idtp.Service.Dtos.Catalog;

namespace Idtp.Service.Interfaces.Services;

public interface IProviderNightlifeService
{
    Task<Result<IReadOnlyList<NightlifeListingDto>>> ListAsync(Guid userId, Guid organizationId, CancellationToken ct = default);
    Task<Result<NightlifeListingDto>> GetAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);
    Task<Result<NightlifeListingDto>> CreateAsync(Guid userId, Guid organizationId, WriteNightlifeListingRequest request, CancellationToken ct = default);
    Task<Result<NightlifeListingDto>> UpdateAsync(Guid userId, Guid organizationId, Guid id, WriteNightlifeListingRequest request, CancellationToken ct = default);
    Task<Result<NightlifeListingDto>> SubmitAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);
    Task<Result<NightlifeListingDto>> WithdrawAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);
}
