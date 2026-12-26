using Idtp.Entity.Common;
using Idtp.Service.Dtos.Catalog;

namespace Idtp.Service.Interfaces.Services;

public interface IProviderRetailService
{
    Task<Result<IReadOnlyList<RetailListingDto>>> ListAsync(Guid userId, Guid organizationId, CancellationToken ct = default);
    Task<Result<RetailListingDto>> GetAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);
    Task<Result<RetailListingDto>> CreateAsync(Guid userId, Guid organizationId, WriteRetailListingRequest request, CancellationToken ct = default);
    Task<Result<RetailListingDto>> UpdateAsync(Guid userId, Guid organizationId, Guid id, WriteRetailListingRequest request, CancellationToken ct = default);
    Task<Result<RetailListingDto>> SubmitAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);
    Task<Result<RetailListingDto>> WithdrawAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);
}
