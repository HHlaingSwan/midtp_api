namespace Idtp.Entity.ValueObjects;

public readonly record struct LocaleCode
{
    public static readonly LocaleCode English = new("en");
    public static readonly LocaleCode Myanmar = new("my");

    public string Value { get; }

    public LocaleCode(string value)
    {
        if (!TryNormalize(value, out var normalized))
        {
            throw new ArgumentException("Unsupported locale code. Supported values are 'en' and 'my'.", nameof(value));
        }

        Value = normalized;
    }

    public static bool TryParse(string? input, out LocaleCode locale)
    {
        if (TryNormalize(input, out var normalized))
        {
            locale = new LocaleCode(normalized);
            return true;
        }

        locale = default;
        return false;
    }

    private static bool TryNormalize(string? input, out string normalized)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            normalized = string.Empty;
            return false;
        }

        var trimmed = input.Trim().ToLowerInvariant();
        if (trimmed is "en" or "my")
        {
            normalized = trimmed;
            return true;
        }

        normalized = string.Empty;
        return false;
    }

    public override string ToString() => Value;
}
