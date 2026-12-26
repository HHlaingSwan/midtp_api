using Idtp.Entity.Common;
using Idtp.Service.Common.Models;
using Idtp.Service.Dtos.Bookings;

namespace Idtp.Service.Interfaces.Services;

public interface IEnquiryService
{
    Task<Result<TravelerEnquiryDto>> CreateEnquiryAsync(
        Guid travelerUserId,
        CreateEnquiryRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<PagedResponse<TravelerEnquiryDto>>> ListMyEnquiriesAsync(
        Guid travelerUserId,
        string? status,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    Task<Result<TravelerEnquiryDto>> GetMyEnquiryAsync(
        Guid travelerUserId,
        Guid enquiryId,
        CancellationToken cancellationToken = default);

    Task<Result<PagedResponse<ProviderEnquiryDto>>> ListProviderEnquiriesAsync(
        Guid actorUserId,
        Guid organizationId,
        string? status,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    Task<Result<ProviderEnquiryDto>> ReplyEnquiryAsync(
        Guid actorUserId,
        Guid organizationId,
        Guid enquiryId,
        ReplyEnquiryRequest request,
        CancellationToken cancellationToken = default);
}
