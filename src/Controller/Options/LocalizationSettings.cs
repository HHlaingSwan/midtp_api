using Idtp.Entity.ValueObjects;

namespace Idtp.Controller.Options;

public sealed class LocalizationSettings
{
    public const string SectionName = "Localization";

    public string DefaultLocale { get; init; } = "en";

    public List<LocalizationLocaleEntry> Locales { get; init; } =
    [
        new() { Code = "en", ShortLabel = "ENG", Label = "English", NativeLabel = "English", IsDefault = true },
        new() { Code = "my", ShortLabel = "MM", Label = "Myanmar", NativeLabel = "မြန်မာ", IsDefault = false }
    ];

    public IEnumerable<SupportedLocaleInfo> ToSupportedLocales() =>
        Locales.Select(l => new SupportedLocaleInfo(l.Code, l.ShortLabel, l.Label, l.NativeLabel, l.IsDefault));
}

public sealed class LocalizationLocaleEntry
{
    public string Code { get; init; } = string.Empty;
    public string ShortLabel { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public string NativeLabel { get; init; } = string.Empty;
    public bool IsDefault { get; init; }
}
