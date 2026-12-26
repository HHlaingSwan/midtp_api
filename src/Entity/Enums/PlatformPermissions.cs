namespace Idtp.Entity.Enums;

public static class PlatformPermissions
{
    public const string UsersManage = "users.manage";
    public const string OrganizationsManage = "organizations.manage";
    public const string GeographyManage = "geography.manage";
    public const string CatalogReview = "catalog.review";
    public const string FeaturedManage = "featured.manage";
    public const string ReportsView = "reports.view";
    public const string AuditView = "audit.view";

    public static readonly IReadOnlyList<PermissionInfo> All =
    [
        new(UsersManage, "Manage Users", "View, create, lock/unlock accounts, and assign staff permissions."),
        new(OrganizationsManage, "Manage Organizations", "Create, verify, and manage business organizations."),
        new(GeographyManage, "Manage Geography", "Manage countries, regions, townships, and nationalities."),
        new(CatalogReview, "Review & Publish Catalog", "Review, approve, publish, and suspend listings and regional tips."),
        new(FeaturedManage, "Manage Featured Listings", "Curate featured hotels, tour packages, and guides."),
        new(ReportsView, "View & Export Reports", "View platform status reports and export operational CSVs."),
        new(AuditView, "View & Export Audit Logs", "Inspect and export security and administrative audit logs.")
    ];

    private static readonly HashSet<string> ValidCodes =
        All.Select(p => p.Code).ToHashSet(StringComparer.Ordinal);

    public static bool IsValid(string code) => ValidCodes.Contains(code);
}

public sealed record PermissionInfo(string Code, string Name, string Description);
