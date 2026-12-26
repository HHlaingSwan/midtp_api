namespace Idtp.Entity.ValueObjects;

public sealed record SupportedLocaleInfo(
    string Code,
    string ShortLabel,
    string Label,
    string NativeLabel,
    bool IsDefault = false);

public readonly record struct LocaleCode
{
    private static SupportedLocaleInfo[] _supportedLocales =
    [
        new("en", "ENG", "English", "English", IsDefault: true),
        new("my", "MM", "Myanmar", "မြန်မာ", IsDefault: false)
    ];

    private static HashSet<string> _supportedCodes = new(["en", "my"], StringComparer.OrdinalIgnoreCase);
    private static string _defaultCode = "en";

    public static LocaleCode Default => new(_defaultCode);
    public static IReadOnlyList<SupportedLocaleInfo> SupportedLocales => _supportedLocales;
    public static IReadOnlyCollection<string> SupportedCodes => _supportedCodes;

    public static string ValidationMessage =>
        $"Unsupported language code. Supported languages: {string.Join(", ", _supportedLocales.Select(l => $"'{l.Code}'"))}.";

    public string Value { get; }

    public LocaleCode(string value)
    {
        if (!TryNormalize(value, out var normalized))
        {
            throw new ArgumentException(ValidationMessage, nameof(value));
        }

        Value = normalized;
    }

    public static void ConfigureSupportedLocales(
        IEnumerable<SupportedLocaleInfo>? configured,
        string? defaultLocale = null)
    {
        var items = (configured ?? [])
            .Where(l => !string.IsNullOrWhiteSpace(l.Code))
            .Select(l =>
            {
                var code = l.Code.Trim().ToLowerInvariant();
                return new SupportedLocaleInfo(
                    Code: code,
                    ShortLabel: string.IsNullOrWhiteSpace(l.ShortLabel) ? code.ToUpperInvariant() : l.ShortLabel.Trim(),
                    Label: string.IsNullOrWhiteSpace(l.Label) ? code : l.Label.Trim(),
                    NativeLabel: string.IsNullOrWhiteSpace(l.NativeLabel) ? l.Label.Trim() : l.NativeLabel.Trim(),
                    IsDefault: l.IsDefault);
            })
            .DistinctBy(l => l.Code, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (items.Length == 0)
        {
            return;
        }

        var chosenDefault = !string.IsNullOrWhiteSpace(defaultLocale)
            ? defaultLocale.Trim().ToLowerInvariant()
            : items.FirstOrDefault(i => i.IsDefault)?.Code ?? items[0].Code;

        if (!items.Any(i => string.Equals(i.Code, chosenDefault, StringComparison.OrdinalIgnoreCase)))
        {
            chosenDefault = items[0].Code;
        }

        _defaultCode = chosenDefault;
        _supportedLocales = items
            .Select(i => i with { IsDefault = string.Equals(i.Code, chosenDefault, StringComparison.OrdinalIgnoreCase) })
            .ToArray();
        _supportedCodes = new HashSet<string>(_supportedLocales.Select(i => i.Code), StringComparer.OrdinalIgnoreCase);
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

    public static string ResolveOrDefault(string? input) =>
        TryNormalize(input, out var normalized) ? normalized : _defaultCode;

    private static bool TryNormalize(string? input, out string normalized)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            normalized = string.Empty;
            return false;
        }

        var trimmed = input.Trim().ToLowerInvariant();
        if (trimmed is "mm" or "my-mm")
        {
            trimmed = "my";
        }

        if (_supportedCodes.Contains(trimmed))
        {
            normalized = trimmed;
            return true;
        }

        var dashIdx = trimmed.IndexOf('-');
        if (dashIdx > 0)
        {
            var primary = trimmed[..dashIdx];
            if (primary == "mm")
            {
                primary = "my";
            }

            if (_supportedCodes.Contains(primary))
            {
                normalized = primary;
                return true;
            }
        }

        normalized = string.Empty;
        return false;
    }

    public override string ToString() => Value;
}
