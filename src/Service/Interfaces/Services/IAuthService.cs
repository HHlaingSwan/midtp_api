using Idtp.Entity.Common;
using Idtp.Service.Dtos.Auth;

namespace Idtp.Service.Interfaces.Services;

public interface IAuthService
{
    Task<Result<AuthSessionResponse>> LoginAsync(
        LoginRequest request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default);

    Task<Result<AuthSessionResponse>> GoogleLoginAsync(
        GoogleLoginRequest request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default);

    Task<Result<AuthMessageResponse>> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<AuthMessageResponse>> VerifyContactAsync(
        VerifyContactRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<AuthMessageResponse>> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<AuthMessageResponse>> ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<AuthSessionResponse>> RefreshSessionAsync(
        string rawToken,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default);

    Task<Result> LogoutAsync(
        string rawToken,
        CancellationToken cancellationToken = default);
}
