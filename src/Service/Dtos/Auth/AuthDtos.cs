using Idtp.Service.Dtos.Me;

namespace Idtp.Service.Dtos.Auth;

public sealed record LoginRequest(string Identifier, string Password);

public sealed record GoogleLoginRequest(string IdToken);

public sealed record RegisterRequest(
    string Email,
    string Password,
    string? DisplayName = null,
    string? Phone = null,
    string? Locale = null);

public sealed record VerifyContactRequest(string Identifier, string Token);

public sealed record ForgotPasswordRequest(string Identifier);

public sealed record ResetPasswordRequest(
    string Identifier,
    string Token,
    string NewPassword);

public sealed record AuthSessionResponse(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    CurrentUserDto User);

public sealed record AuthMessageResponse(string Message);
