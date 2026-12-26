using Idtp.Entity.Common;
using Idtp.Service.Dtos.Catalog;

namespace Idtp.Service.Interfaces.Services;

public interface IProviderGroundTransportService
{
    Task<Result<IReadOnlyList<GroundTransportListingDto>>> ListAsync(Guid userId, Guid organizationId, CancellationToken ct = default);
    Task<Result<GroundTransportListingDto>> GetAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);
    Task<Result<GroundTransportListingDto>> CreateAsync(Guid userId, Guid organizationId, WriteGroundTransportListingRequest request, CancellationToken ct = default);
    Task<Result<GroundTransportListingDto>> UpdateAsync(Guid userId, Guid organizationId, Guid id, WriteGroundTransportListingRequest request, CancellationToken ct = default);
    Task<Result<GroundTransportListingDto>> SubmitAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);
    Task<Result<GroundTransportListingDto>> WithdrawAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);
}
