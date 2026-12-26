using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Idtp.Service.Services;

public static class TokenHelper
{
    public static string GenerateSecureToken()
    {
        Span<byte> randomBytes = stackalloc byte[32];
        RandomNumberGenerator.Fill(randomBytes);
        return Base64Url.EncodeToString(randomBytes);
    }

    public static string HashToken(string rawToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rawToken);

        var inputBytes = Encoding.UTF8.GetBytes(rawToken);
        Span<byte> hashBytes = stackalloc byte[32];
        SHA256.HashData(inputBytes, hashBytes);
        return Convert.ToHexStringLower(hashBytes);
    }

    public static bool VerifyTokenHash(string rawToken, string? expectedHexHash)
    {
        if (string.IsNullOrWhiteSpace(rawToken) || string.IsNullOrWhiteSpace(expectedHexHash))
        {
            return false;
        }

        var computed = HashToken(rawToken);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(computed),
            Encoding.ASCII.GetBytes(expectedHexHash));
    }
}
