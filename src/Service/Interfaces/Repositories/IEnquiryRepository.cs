using Idtp.Entity.Entities;
using Idtp.Entity.Enums;

namespace Idtp.Service.Interfaces.Repositories;

public interface IEnquiryRepository
{
    Task<Enquiry?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Enquiry> Items, int TotalCount)> ListByTravelerAsync(
        Guid travelerUserId,
        EnquiryStatus? status,
        int offset,
        int limit,
        CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Enquiry> Items, int TotalCount)> ListByOrganizationAsync(
        Guid organizationId,
        EnquiryStatus? status,
        int offset,
        int limit,
        CancellationToken cancellationToken = default);

    void Add(Enquiry enquiry);
    void Update(Enquiry enquiry);
}
