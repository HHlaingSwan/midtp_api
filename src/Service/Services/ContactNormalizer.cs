using System.Net.Mail;

namespace Idtp.Service.Services;

internal static class ContactNormalizer
{
    public static bool TryNormalizeEmail(string? rawEmail, out string normalizedEmail)
    {
        normalizedEmail = string.Empty;
        if (string.IsNullOrWhiteSpace(rawEmail))
        {
            return false;
        }

        var trimmed = rawEmail.Trim().ToLowerInvariant();
        if (trimmed.Length > 254 || !MailAddress.TryCreate(trimmed, out var parsed) || parsed.Address != trimmed)
        {
            return false;
        }

        normalizedEmail = trimmed;
        return true;
    }

    public static bool TryNormalizePhone(string? rawPhone, out string normalizedPhone)
    {
        normalizedPhone = string.Empty;
        if (string.IsNullOrWhiteSpace(rawPhone))
        {
            return false;
        }

        var trimmed = rawPhone.Trim();
        var hasLeadingPlus = trimmed.StartsWith('+');
        var digits = new string(trimmed.Where(char.IsAsciiDigit).ToArray());

        if (digits.Length is < 7 or > 15)
        {
            return false;
        }

        normalizedPhone = hasLeadingPlus ? $"+{digits}" : digits;
        return true;
    }

    public static (string? Email, string? Phone) ParseIdentifier(string? identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            return (null, null);
        }

        if (identifier.Contains('@', StringComparison.Ordinal))
        {
            return TryNormalizeEmail(identifier, out var email) ? (email, null) : (null, null);
        }

        return TryNormalizePhone(identifier, out var phone) ? (null, phone) : (null, null);
    }
}
