namespace Idtp.DBAccess.Security;

public sealed class GoogleAuthOptions
{
    public const string SectionName = "GoogleAuth";

    public bool Enabled { get; init; } = true;
    public string[] AllowedClientIds { get; init; } = [];
}
