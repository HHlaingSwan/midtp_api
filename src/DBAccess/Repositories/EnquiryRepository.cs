using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Idtp.DBAccess.Repositories;

internal sealed class EnquiryRepository(AppDbContext dbContext) : IEnquiryRepository
{
    public Task<Enquiry?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Enquiries.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<Enquiry> Items, int TotalCount)> ListByTravelerAsync(
        Guid travelerUserId,
        EnquiryStatus? status,
        int offset,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Enquiries.Where(e => e.TravelerUserId == travelerUserId);
        if (status.HasValue)
        {
            query = query.Where(e => e.Status == status.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(e => e.CreatedAt)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<(IReadOnlyList<Enquiry> Items, int TotalCount)> ListByOrganizationAsync(
        Guid organizationId,
        EnquiryStatus? status,
        int offset,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Enquiries.Where(e => e.OrganizationId == organizationId);
        if (status.HasValue)
        {
            query = query.Where(e => e.Status == status.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(e => e.CreatedAt)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public void Add(Enquiry enquiry) => dbContext.Enquiries.Add(enquiry);

    public void Update(Enquiry enquiry) => dbContext.Enquiries.Update(enquiry);
}
