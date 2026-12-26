namespace Idtp.Service.Common.Interfaces;

public sealed record GoogleUserPayload(
    string SubjectId,
    string Email,
    bool EmailVerified,
    string? DisplayName);

public interface IGoogleTokenVerifier
{
    Task<GoogleUserPayload?> VerifyIdTokenAsync(string idToken, CancellationToken cancellationToken = default);
}
