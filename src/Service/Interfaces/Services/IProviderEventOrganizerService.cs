using Idtp.Entity.Common;
using Idtp.Service.Dtos.Catalog;

namespace Idtp.Service.Interfaces.Services;

public interface IProviderEventOrganizerService
{
    Task<Result<IReadOnlyList<EventOrganizerListingDto>>> ListAsync(Guid userId, Guid organizationId, CancellationToken ct = default);
    Task<Result<EventOrganizerListingDto>> GetAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);
    Task<Result<EventOrganizerListingDto>> CreateAsync(Guid userId, Guid organizationId, WriteEventOrganizerListingRequest request, CancellationToken ct = default);
    Task<Result<EventOrganizerListingDto>> UpdateAsync(Guid userId, Guid organizationId, Guid id, WriteEventOrganizerListingRequest request, CancellationToken ct = default);
    Task<Result<EventOrganizerListingDto>> SubmitAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);
    Task<Result<EventOrganizerListingDto>> WithdrawAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);
}
