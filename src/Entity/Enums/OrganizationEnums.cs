namespace Idtp.Entity.Enums;

public enum OrganizationStatus
{
    PendingVerification = 0,
    Verified = 1,
    Suspended = 2
}

public enum OrganizationMemberRole
{
    Owner = 0,
    Manager = 1,
    Staff = 2
}

public enum OrganizationMemberStatus
{
    Invited = 0,
    Active = 1,
    Revoked = 2
}

public static class OrganizationPermissions
{
    public const string CatalogEdit = "catalog.edit";
    public const string CatalogSubmit = "catalog.submit";
    public const string BookingReview = "booking.review";
    public const string MembersManage = "members.manage";
    public const string MediaManage = "media.manage";
    public const string AnalyticsView = "analytics.view";

    public static readonly IReadOnlyList<string> All =
    [
        CatalogEdit,
        CatalogSubmit,
        BookingReview,
        MembersManage,
        MediaManage,
        AnalyticsView
    ];

    private static readonly HashSet<string> ValidSet =
        All.ToHashSet(StringComparer.Ordinal);

    public static bool IsValid(string code) => ValidSet.Contains(code);
}
