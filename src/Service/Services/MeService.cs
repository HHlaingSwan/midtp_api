using Idtp.Entity.Common;
using Idtp.Entity.ValueObjects;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Dtos;
using Idtp.Service.Dtos.Me;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed class MeService(
    IUserRepository userRepository,
    IOrganizationRepository organizationRepository,
    ISessionRepository sessionRepository,
    IPasswordHasher passwordHasher,
    IAuditService auditService,
    IUnitOfWork unitOfWork,
    IClock clock) : IMeService
{
    public async Task<Result<CurrentUserDto>> GetMeAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result<CurrentUserDto>.Failure(AppError.NotFound("user_not_found", "Account was not found."));
        }

        var memberships = await organizationRepository.ListActiveMembershipsForUserAsync(userId, cancellationToken);
        return Result<CurrentUserDto>.Success(user.ToCurrentUserDto(memberships));
    }

    public async Task<Result<CurrentUserDto>> UpdateProfileAsync(
        Guid userId,
        UpdateMyProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var user = await userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result<CurrentUserDto>.Failure(
                AppError.NotFound("user_not_found", "Account was not found."));
        }

        if (ConcurrencyGuard.Check(user, request.ExpectedVersion) is { } conflict)
        {
            return Result<CurrentUserDto>.Failure(conflict);
        }

        if (request.Locale is not null)
        {
            if (!LocaleCode.TryParse(request.Locale, out var parsedLocale))
            {
                return Result<CurrentUserDto>.Failure(
                    AppError.Validation("invalid_locale", LocaleCode.ValidationMessage));
            }
            user.Locale = parsedLocale.Value;
        }

        if (request.NationalityCode is not null)
        {
            var code = request.NationalityCode.Trim().ToUpperInvariant();
            if (code.Length is not (0 or 2) || !code.All(char.IsAsciiLetter))
            {
                return Result<CurrentUserDto>.Failure(
                    AppError.Validation("invalid_nationality", "Nationality code must be a 2-letter ISO country code."));
            }
            user.NationalityCode = code.Length == 0 ? null : code;
        }

        user.DisplayName = string.IsNullOrWhiteSpace(request.DisplayName) ? null : request.DisplayName.Trim();
        user.Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim();
        user.RegionId = request.RegionId;

        userRepository.Update(user);
        auditService.Record(user.Id, "user.profile_updated", "User", user.Id.ToString("D"));
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var memberships = await organizationRepository.ListActiveMembershipsForUserAsync(userId, cancellationToken);
        return Result<CurrentUserDto>.Success(user.ToCurrentUserDto(memberships));
    }

    public async Task<Result> ChangePasswordAsync(
        Guid userId,
        Guid currentSessionId,
        ChangeMyPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrEmpty(request.NewPassword) || request.NewPassword.Length < AuthService.MinPasswordLength)
        {
            return Result.Failure(
                AppError.Validation("weak_password", $"New password must be at least {AuthService.MinPasswordLength} characters."));
        }

        var user = await userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result.Failure(AppError.NotFound("user_not_found", "Account was not found."));
        }

        if (string.IsNullOrEmpty(user.PasswordHash) || !passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
        {
            return Result.Failure(
                AppError.Validation("incorrect_current_password", "Current password is incorrect."));
        }

        user.PasswordHash = passwordHasher.Hash(request.NewPassword);
        userRepository.Update(user);

        await sessionRepository.RevokeAllForUserAsync(
            userId,
            clock.UtcNow,
            exceptSessionId: currentSessionId,
            cancellationToken: cancellationToken);

        auditService.Record(user.Id, "auth.password_changed", "User", user.Id.ToString("D"));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
