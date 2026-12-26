namespace Idtp.Entity.Entities;

public sealed class Nationality
{
    public required string CountryCode { get; set; }
    public required string NameEn { get; set; }
    public required string NameMy { get; set; }
    public bool IsActive { get; set; } = true;

    public string GetLocalizedName(string locale) =>
        string.Equals(locale, "my", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(NameMy)
            ? NameMy
            : NameEn;
}
