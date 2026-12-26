using Idtp.Entity.Common;
using Idtp.Service.Dtos.Catalog;

namespace Idtp.Service.Interfaces.Services;

public interface IProviderSpecialtyCatalogService
{
    Task<Result<IReadOnlyList<DiningListingDto>>> ListDiningAsync(Guid userId, Guid organizationId, CancellationToken ct = default);
    Task<Result<DiningListingDto>> CreateDiningAsync(Guid userId, Guid organizationId, WriteDiningListingRequest request, CancellationToken ct = default);
    Task<Result<DiningListingDto>> UpdateDiningAsync(Guid userId, Guid organizationId, Guid id, WriteDiningListingRequest request, CancellationToken ct = default);
    Task<Result<DiningListingDto>> SubmitDiningAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);

    Task<Result<IReadOnlyList<WellnessListingDto>>> ListWellnessAsync(Guid userId, Guid organizationId, CancellationToken ct = default);
    Task<Result<WellnessListingDto>> CreateWellnessAsync(Guid userId, Guid organizationId, WriteWellnessListingRequest request, CancellationToken ct = default);
    Task<Result<WellnessListingDto>> UpdateWellnessAsync(Guid userId, Guid organizationId, Guid id, WriteWellnessListingRequest request, CancellationToken ct = default);
    Task<Result<WellnessListingDto>> SubmitWellnessAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);

    Task<Result<IReadOnlyList<NightlifeListingDto>>> ListNightlifeAsync(Guid userId, Guid organizationId, CancellationToken ct = default);
    Task<Result<NightlifeListingDto>> CreateNightlifeAsync(Guid userId, Guid organizationId, WriteNightlifeListingRequest request, CancellationToken ct = default);
    Task<Result<NightlifeListingDto>> UpdateNightlifeAsync(Guid userId, Guid organizationId, Guid id, WriteNightlifeListingRequest request, CancellationToken ct = default);
    Task<Result<NightlifeListingDto>> SubmitNightlifeAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);

    Task<Result<IReadOnlyList<GroundTransportListingDto>>> ListGroundTransportAsync(Guid userId, Guid organizationId, CancellationToken ct = default);
    Task<Result<GroundTransportListingDto>> CreateGroundTransportAsync(Guid userId, Guid organizationId, WriteGroundTransportListingRequest request, CancellationToken ct = default);
    Task<Result<GroundTransportListingDto>> UpdateGroundTransportAsync(Guid userId, Guid organizationId, Guid id, WriteGroundTransportListingRequest request, CancellationToken ct = default);
    Task<Result<GroundTransportListingDto>> SubmitGroundTransportAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);

    Task<Result<IReadOnlyList<RetailListingDto>>> ListRetailAsync(Guid userId, Guid organizationId, CancellationToken ct = default);
    Task<Result<RetailListingDto>> CreateRetailAsync(Guid userId, Guid organizationId, WriteRetailListingRequest request, CancellationToken ct = default);
    Task<Result<RetailListingDto>> UpdateRetailAsync(Guid userId, Guid organizationId, Guid id, WriteRetailListingRequest request, CancellationToken ct = default);
    Task<Result<RetailListingDto>> SubmitRetailAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);

    Task<Result<IReadOnlyList<EventOrganizerListingDto>>> ListEventOrganizersAsync(Guid userId, Guid organizationId, CancellationToken ct = default);
    Task<Result<EventOrganizerListingDto>> CreateEventOrganizerAsync(Guid userId, Guid organizationId, WriteEventOrganizerListingRequest request, CancellationToken ct = default);
    Task<Result<EventOrganizerListingDto>> UpdateEventOrganizerAsync(Guid userId, Guid organizationId, Guid id, WriteEventOrganizerListingRequest request, CancellationToken ct = default);
    Task<Result<EventOrganizerListingDto>> SubmitEventOrganizerAsync(Guid userId, Guid organizationId, Guid id, CancellationToken ct = default);
}
