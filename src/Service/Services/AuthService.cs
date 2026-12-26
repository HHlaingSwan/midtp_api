using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Entity.ValueObjects;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Dtos;
using Idtp.Service.Dtos.Auth;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Interfaces.Services;

namespace Idtp.Service.Services;

public sealed class AuthService(
    IUserRepository userRepository,
    IOrganizationRepository organizationRepository,
    ISessionRepository sessionRepository,
    IPasswordHasher passwordHasher,
    IGoogleTokenVerifier googleTokenVerifier,
    IEmailSender emailSender,
    IAuditService auditService,
    ICurrentUser currentUser,
    IUnitOfWork unitOfWork,
    IClock clock) : IAuthService
{
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(12);
    public static readonly TimeSpan TokenLifetime = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    public const int MaxFailedLoginAttempts = 5;
    public const int MinPasswordLength = 8;

    public async Task<Result<AuthSessionResponse>> LoginAsync(
        LoginRequest request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var (email, phone) = ContactNormalizer.ParseIdentifier(request.Identifier);
        if (email is null && phone is null || string.IsNullOrEmpty(request.Password))
        {
            return Result<AuthSessionResponse>.Failure(
                AppError.Unauthorized("invalid_credentials", "The supplied email/phone or password is incorrect."));
        }

        var user = email is not null
            ? await userRepository.GetByEmailAsync(email, cancellationToken)
            : await userRepository.GetByPhoneAsync(phone!, cancellationToken);

        var now = clock.UtcNow;
        if (user is null || string.IsNullOrEmpty(user.PasswordHash) || user.IsLockedOut(now))
        {
            return Result<AuthSessionResponse>.Failure(
                AppError.Unauthorized("invalid_credentials", "The supplied email/phone or password is incorrect."));
        }

        if (!passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            user.FailedLoginCount++;
            if (user.FailedLoginCount >= MaxFailedLoginAttempts)
            {
                user.LockedUntil = now.Add(LockoutDuration);
            }

            userRepository.Update(user);
            auditService.Record(
                user.Id,
                "auth.login",
                "User",
                user.Id.ToString("D"),
                outcome: "Failed",
                details: new { user.FailedLoginCount, Locked = user.LockedUntil.HasValue },
                actorEmail: user.Email,
                ipAddress: ipAddress);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<AuthSessionResponse>.Failure(
                AppError.Unauthorized("invalid_credentials", "The supplied email/phone or password is incorrect."));
        }

        user.FailedLoginCount = 0;
        if (user.Status == UserStatus.Locked && user.LockedUntil <= now)
        {
            user.Status = UserStatus.Active;
        }
        user.LockedUntil = null;
        user.LastLoginAt = now;
        userRepository.Update(user);

        var memberships = await organizationRepository.ListActiveMembershipsForUserAsync(user.Id, cancellationToken);
        var sessionResponse = CreateSessionForUser(user, memberships, now, ipAddress, userAgent);
        auditService.Record(
            user.Id,
            "auth.login",
            "User",
            user.Id.ToString("D"),
            details: new { Audience = user.Audience.ToString() },
            actorEmail: user.Email,
            ipAddress: ipAddress);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<AuthSessionResponse>.Success(sessionResponse);
    }

    public async Task<Result<AuthSessionResponse>> GoogleLoginAsync(
        GoogleLoginRequest request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.IdToken))
        {
            return Result<AuthSessionResponse>.Failure(
                AppError.Validation("missing_id_token", "Google ID token is required."));
        }

        var payload = await googleTokenVerifier.VerifyIdTokenAsync(request.IdToken, cancellationToken);
        if (payload is null || !payload.EmailVerified || !ContactNormalizer.TryNormalizeEmail(payload.Email, out var email))
        {
            return Result<AuthSessionResponse>.Failure(
                AppError.Unauthorized("invalid_google_token", "Google sign-in token could not be verified."));
        }

        var now = clock.UtcNow;
        var user = await userRepository.GetByGoogleIdAsync(payload.SubjectId, cancellationToken)
                   ?? await userRepository.GetByEmailAsync(email, cancellationToken);

        if (user is not null)
        {
            if (user.Audience != UserAudience.PublicUser)
            {
                return Result<AuthSessionResponse>.Failure(
                    AppError.Forbidden("audience_not_allowed", "Staff and organization accounts must sign in with password credentials."));
            }

            if (user.IsLockedOut(now))
            {
                return Result<AuthSessionResponse>.Failure(
                    AppError.Forbidden("account_disabled", "This account is currently locked or disabled."));
            }

            user.GoogleId ??= payload.SubjectId;
            user.EmailVerified = true;
            user.DisplayName ??= payload.DisplayName;
            user.LastLoginAt = now;
            userRepository.Update(user);
        }
        else
        {
            user = new User
            {
                Id = Guid.NewGuid(),
                Email = email,
                GoogleId = payload.SubjectId,
                DisplayName = payload.DisplayName,
                Audience = UserAudience.PublicUser,
                Status = UserStatus.Active,
                EmailVerified = true,
                Locale = "en",
                LastLoginAt = now,
                CreatedAt = now
            };
            userRepository.Add(user);
        }

        var memberships = await organizationRepository.ListActiveMembershipsForUserAsync(user.Id, cancellationToken);
        var sessionResponse = CreateSessionForUser(user, memberships, now, ipAddress, userAgent);
        auditService.Record(
            user.Id,
            "auth.google_login",
            "User",
            user.Id.ToString("D"),
            actorEmail: user.Email,
            ipAddress: ipAddress);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<AuthSessionResponse>.Success(sessionResponse);
    }

    public async Task<Result<AuthMessageResponse>> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!ContactNormalizer.TryNormalizeEmail(request.Email, out var email))
        {
            return Result<AuthMessageResponse>.Failure(
                AppError.Validation("invalid_email", "A valid email address is required."));
        }

        if (string.IsNullOrEmpty(request.Password) || request.Password.Length < MinPasswordLength)
        {
            return Result<AuthMessageResponse>.Failure(
                AppError.Validation("weak_password", $"Password must be at least {MinPasswordLength} characters."));
        }

        string? phone = null;
        if (!string.IsNullOrWhiteSpace(request.Phone))
        {
            if (!ContactNormalizer.TryNormalizePhone(request.Phone, out var normalizedPhone))
            {
                return Result<AuthMessageResponse>.Failure(
                    AppError.Validation("invalid_phone", "Phone number must contain 7 to 15 digits."));
            }
            phone = normalizedPhone;
        }

        var locale = LocaleCode.Default.Value;
        if (!string.IsNullOrWhiteSpace(request.Locale))
        {
            if (!LocaleCode.TryParse(request.Locale, out var parsedLocale))
            {
                return Result<AuthMessageResponse>.Failure(
                    AppError.Validation("invalid_locale", LocaleCode.ValidationMessage));
            }
            locale = parsedLocale.Value;
        }

        if (await userRepository.EmailExistsAsync(email, cancellationToken: cancellationToken))
        {
            return Result<AuthMessageResponse>.Failure(
                AppError.Conflict("email_already_registered", "An account with this email already exists."));
        }

        if (phone is not null && await userRepository.PhoneExistsAsync(phone, cancellationToken: cancellationToken))
        {
            return Result<AuthMessageResponse>.Failure(
                AppError.Conflict("phone_already_registered", "An account with this phone number already exists."));
        }

        var now = clock.UtcNow;
        var verificationToken = TokenHelper.GenerateSecureToken();

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            Phone = phone,
            PasswordHash = passwordHasher.Hash(request.Password),
            DisplayName = string.IsNullOrWhiteSpace(request.DisplayName) ? null : request.DisplayName.Trim(),
            Audience = UserAudience.PublicUser,
            Status = UserStatus.Active,
            Locale = locale,
            VerificationTokenHash = TokenHelper.HashToken(verificationToken),
            VerificationExpiresAt = now.Add(TokenLifetime),
            CreatedAt = now
        };

        userRepository.Add(user);
        emailSender.Enqueue(
            email,
            "Verify your MIDTP account",
            $"Welcome to MIDTP! Your email verification code/token is: {verificationToken} (valid for 30 minutes).");
        auditService.Record(
            user.Id,
            "auth.register",
            "User",
            user.Id.ToString("D"),
            actorEmail: user.Email);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<AuthMessageResponse>.Success(
            new AuthMessageResponse("Registration completed successfully."));
    }

    public async Task<Result<AuthMessageResponse>> VerifyContactAsync(
        VerifyContactRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var (email, phone) = ContactNormalizer.ParseIdentifier(request.Identifier);
        var user = email is not null
            ? await userRepository.GetByEmailAsync(email, cancellationToken)
            : phone is not null
                ? await userRepository.GetByPhoneAsync(phone, cancellationToken)
                : null;

        var now = clock.UtcNow;
        if (user is null ||
            user.VerificationExpiresAt is null ||
            user.VerificationExpiresAt <= now ||
            !TokenHelper.VerifyTokenHash(request.Token, user.VerificationTokenHash))
        {
            return Result<AuthMessageResponse>.Failure(
                AppError.Validation("invalid_verification_token", "The verification token is invalid or has expired."));
        }

        if (email is not null)
        {
            user.EmailVerified = true;
        }
        else
        {
            user.PhoneVerified = true;
        }

        if (user.Status == UserStatus.PendingVerification)
        {
            user.Status = UserStatus.Active;
        }

        user.VerificationTokenHash = null;
        user.VerificationExpiresAt = null;
        userRepository.Update(user);
        auditService.Record(
            user.Id,
            "auth.contact_verified",
            "User",
            user.Id.ToString("D"),
            actorEmail: user.Email);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<AuthMessageResponse>.Success(
            new AuthMessageResponse("Contact verified successfully."));
    }

    public async Task<Result<AuthMessageResponse>> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var (email, phone) = ContactNormalizer.ParseIdentifier(request.Identifier);
        var user = email is not null
            ? await userRepository.GetByEmailAsync(email, cancellationToken)
            : phone is not null
                ? await userRepository.GetByPhoneAsync(phone, cancellationToken)
                : null;

        var now = clock.UtcNow;
        if (user is not null && user.Status != UserStatus.Disabled)
        {
            var resetToken = TokenHelper.GenerateSecureToken();
            user.ResetTokenHash = TokenHelper.HashToken(resetToken);
            user.ResetExpiresAt = now.Add(TokenLifetime);
            userRepository.Update(user);
            if (!string.IsNullOrWhiteSpace(user.Email))
            {
                emailSender.Enqueue(
                    user.Email,
                    "MIDTP Password Reset Code",
                    $"Your MIDTP password reset token is: {resetToken} (valid for 30 minutes).");
            }
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result<AuthMessageResponse>.Success(
            new AuthMessageResponse("If a matching account exists, password reset instructions have been issued."));
    }

    public async Task<Result<AuthMessageResponse>> ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrEmpty(request.NewPassword) || request.NewPassword.Length < MinPasswordLength)
        {
            return Result<AuthMessageResponse>.Failure(
                AppError.Validation("weak_password", $"Password must be at least {MinPasswordLength} characters."));
        }

        var (email, phone) = ContactNormalizer.ParseIdentifier(request.Identifier);
        var user = email is not null
            ? await userRepository.GetByEmailAsync(email, cancellationToken)
            : phone is not null
                ? await userRepository.GetByPhoneAsync(phone, cancellationToken)
                : null;

        var now = clock.UtcNow;
        if (user is null ||
            user.Status == UserStatus.Disabled ||
            user.ResetExpiresAt is null ||
            user.ResetExpiresAt <= now ||
            !TokenHelper.VerifyTokenHash(request.Token, user.ResetTokenHash))
        {
            return Result<AuthMessageResponse>.Failure(
                AppError.Validation("invalid_reset_token", "The password reset token is invalid or has expired."));
        }

        user.PasswordHash = passwordHasher.Hash(request.NewPassword);
        user.ResetTokenHash = null;
        user.ResetExpiresAt = null;
        user.FailedLoginCount = 0;
        user.LockedUntil = null;
        userRepository.Update(user);

        await sessionRepository.RevokeAllForUserAsync(user.Id, now, cancellationToken: cancellationToken);
        auditService.Record(
            user.Id,
            "auth.password_changed",
            "User",
            user.Id.ToString("D"),
            details: new { Method = "ResetToken" },
            actorEmail: user.Email);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<AuthMessageResponse>.Success(
            new AuthMessageResponse("Password has been reset successfully."));
    }

    public async Task<Result<AuthSessionResponse>> RefreshSessionAsync(
        string rawToken,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            return Result<AuthSessionResponse>.Failure(
                AppError.Unauthorized("invalid_session", "Session token is missing or invalid."));
        }

        var now = clock.UtcNow;
        var currentHash = TokenHelper.HashToken(rawToken);
        var existingSession = await sessionRepository.GetActiveWithUserByTokenHashAsync(currentHash, now, cancellationToken);

        if (existingSession?.User is null || existingSession.User.IsLockedOut(now))
        {
            return Result<AuthSessionResponse>.Failure(
                AppError.Unauthorized("invalid_session", "Session is expired, revoked, or no longer eligible."));
        }

        existingSession.RevokedAt = now;
        sessionRepository.Update(existingSession);

        var memberships = await organizationRepository.ListActiveMembershipsForUserAsync(existingSession.User.Id, cancellationToken);
        var nextSession = CreateSessionForUser(existingSession.User, memberships, now, ipAddress, userAgent);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<AuthSessionResponse>.Success(nextSession);
    }

    public async Task<Result> LogoutAsync(
        string rawToken,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(rawToken))
        {
            var hash = TokenHelper.HashToken(rawToken);
            await sessionRepository.RevokeByTokenHashAsync(hash, clock.UtcNow, cancellationToken);
            if (currentUser.IsAuthenticated)
            {
                auditService.Record(currentUser.UserId, "auth.logout", "User", currentUser.UserId.ToString("D"));
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }

        return Result.Success();
    }

    private AuthSessionResponse CreateSessionForUser(
        User user,
        IReadOnlyList<OrganizationMember> memberships,
        DateTimeOffset now,
        string? ipAddress,
        string? userAgent)
    {
        var rawToken = TokenHelper.GenerateSecureToken();
        var session = new UserSession
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = TokenHelper.HashToken(rawToken),
            CreatedAt = now,
            ExpiresAt = now.Add(SessionLifetime),
            IpAddress = ipAddress,
            UserAgent = userAgent is { Length: > 512 } ? userAgent[..512] : userAgent
        };

        sessionRepository.Add(session);
        return new AuthSessionResponse(rawToken, session.ExpiresAt, user.ToCurrentUserDto(memberships));
    }
}
