using Idtp.Entity.Common;
using Idtp.Service.Dtos.Catalog;

namespace Idtp.Service.Interfaces.Services;

public interface IProviderDiningService
{
    Task<Result<IReadOnlyList<DiningListingDto>>> ListAsync(Guid userId, Guid organizationId, CancellationToken ct = default);
    Task<Result<DiningListingDto>> GetAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);
    Task<Result<DiningListingDto>> CreateAsync(Guid userId, Guid organizationId, WriteDiningListingRequest request, CancellationToken ct = default);
    Task<Result<DiningListingDto>> UpdateAsync(Guid userId, Guid organizationId, Guid id, WriteDiningListingRequest request, CancellationToken ct = default);
    Task<Result<DiningListingDto>> SubmitAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);
    Task<Result<DiningListingDto>> WithdrawAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);
}
