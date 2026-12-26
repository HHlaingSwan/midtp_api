using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Idtp.Service.Common.Interfaces;
using Microsoft.Extensions.Options;

namespace Idtp.DBAccess.Security;

internal sealed class GoogleTokenVerifier(
    HttpClient httpClient,
    IOptions<GoogleAuthOptions> options) : IGoogleTokenVerifier
{
    public async Task<GoogleUserPayload?> VerifyIdTokenAsync(
        string idToken,
        CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        if (!settings.Enabled || string.IsNullOrWhiteSpace(idToken))
        {
            return null;
        }

        var url = $"https://oauth2.googleapis.com/tokeninfo?id_token={Uri.EscapeDataString(idToken)}";
        using var response = await httpClient.GetAsync(url, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var info = await response.Content.ReadFromJsonAsync<GoogleTokenInfoDto>(cancellationToken: cancellationToken);
        if (info is null ||
            string.IsNullOrWhiteSpace(info.Subject) ||
            string.IsNullOrWhiteSpace(info.Email))
        {
            return null;
        }

        if (settings.AllowedClientIds.Length > 0 &&
            !settings.AllowedClientIds.Contains(info.Audience, StringComparer.Ordinal))
        {
            return null;
        }

        var isVerified = string.Equals(info.EmailVerified, "true", StringComparison.OrdinalIgnoreCase);
        return new GoogleUserPayload(info.Subject, info.Email, isVerified, info.Name);
    }

    private sealed record GoogleTokenInfoDto(
        [property: JsonPropertyName("sub")] string? Subject,
        [property: JsonPropertyName("aud")] string? Audience,
        [property: JsonPropertyName("email")] string? Email,
        [property: JsonPropertyName("email_verified")] string? EmailVerified,
        [property: JsonPropertyName("name")] string? Name);
}
