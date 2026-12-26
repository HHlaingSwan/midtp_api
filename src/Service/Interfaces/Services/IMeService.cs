using Idtp.Entity.Common;
using Idtp.Service.Dtos.Me;

namespace Idtp.Service.Interfaces.Services;

public interface IMeService
{
    Task<Result<CurrentUserDto>> GetMeAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<Result<CurrentUserDto>> UpdateProfileAsync(
        Guid userId,
        UpdateMyProfileRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> ChangePasswordAsync(
        Guid userId,
        Guid currentSessionId,
        ChangeMyPasswordRequest request,
        CancellationToken cancellationToken = default);
}
