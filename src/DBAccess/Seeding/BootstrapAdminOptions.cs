namespace Idtp.DBAccess.Seeding;

public sealed class BootstrapAdminOptions
{
    public const string SectionName = "BootstrapAdmin";

    public bool Enabled { get; init; }
    public string? Email { get; init; }
    public string? Password { get; init; }
    public string DisplayName { get; init; } = "Platform Superadmin";
}
