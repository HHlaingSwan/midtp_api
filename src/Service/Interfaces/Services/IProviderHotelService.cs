using Idtp.Entity.Common;
using Idtp.Service.Dtos.Catalog;

namespace Idtp.Service.Interfaces.Services;

public interface IProviderHotelService
{
    Task<Result<IReadOnlyList<PropertyDto>>> ListHotelsAsync(
        Guid userId,
        Guid organizationId,
        CancellationToken cancellationToken = default);

    Task<Result<PropertyDto>> GetHotelAsync(
        Guid userId,
        Guid organizationId,
        Guid propertyId,
        CancellationToken cancellationToken = default);

    Task<Result<PropertyDto>> CreateHotelAsync(
        Guid userId,
        Guid organizationId,
        WritePropertyRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<PropertyDto>> UpdateHotelAsync(
        Guid userId,
        Guid organizationId,
        Guid propertyId,
        WritePropertyRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<PropertyDto>> SubmitHotelAsync(
        Guid userId,
        Guid organizationId,
        Guid propertyId,
        CancellationToken cancellationToken = default);

    Task<Result<PropertyDto>> WithdrawHotelAsync(
        Guid userId,
        Guid organizationId,
        Guid propertyId,
        CancellationToken cancellationToken = default);

    Task<Result<RoomTypeDto>> CreateRoomTypeAsync(
        Guid userId,
        Guid organizationId,
        Guid propertyId,
        WriteRoomTypeRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<RoomTypeDto>> UpdateRoomTypeAsync(
        Guid userId,
        Guid organizationId,
        Guid propertyId,
        Guid roomTypeId,
        WriteRoomTypeRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> DeleteRoomTypeAsync(
        Guid userId,
        Guid organizationId,
        Guid propertyId,
        Guid roomTypeId,
        CancellationToken cancellationToken = default);
}
