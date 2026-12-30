namespace Idtp.Entity.Enums;

public static class PermissionScopes
{
    public const string Platform = "Platform";
    public const string Organization = "Organization";
}

public static class PlatformPermissions
{
    public const string UsersManage = "users.manage";
    public const string RolesManage = "roles.manage";
    public const string OrganizationsManage = "organizations.manage";
    public const string GeographyManage = "geography.manage";
    public const string CatalogReview = "catalog.review";
    public const string CatalogPublish = "catalog.publish";
    public const string FeaturedManage = "featured.manage";
    public const string ReportsView = "reports.view";
    public const string AuditView = "audit.view";

    public static readonly IReadOnlyList<PermissionInfo> All =
    [
        new(UsersManage, "Manage Users", "အကောင့်များ စီမံရန်", "View, create, lock/unlock accounts, and assign staff roles.", "ဝန်ထမ်းအကောင့်များ ဖန်တီးခြင်း၊ ပိတ်/ဖွင့်ခြင်းနှင့် တာဝန်သတ်မှတ်ခြင်း။"),
        new(RolesManage, "Manage Roles & Permissions", "ရာထူးနှင့် ခွင့်ပြုချက် စီမံရန်", "Create, edit, and delete platform roles and permission assignments.", "ပလပ်ဖောင်း ရာထူးတာဝန်များနှင့် ခွင့်ပြုချက်များ သတ်မှတ်စီမံခြင်း။"),
        new(OrganizationsManage, "Manage Organizations", "လုပ်ငန်းများ စီမံရန်", "Create, verify, and manage business organizations.", "ခရီးသွားလုပ်ငန်းများ ဖန်တီးခြင်း၊ စိစစ်အတည်ပြုခြင်းနှင့် စီမံခြင်း။"),
        new(GeographyManage, "Manage Geography", "နယ်မြေများ စီမံရန်", "Manage countries, regions, townships, and nationalities.", "နိုင်ငံ၊ ပြည်နယ်/တိုင်းဒေသကြီးနှင့် မြို့နယ်များ စီမံခြင်း။"),
        new(CatalogReview, "Review Catalog", "စာရင်းများ စိစစ်ရန်", "View, inspect, return for changes, and suspend listings in assigned regions.", "သတ်မှတ်နယ်မြေအတွင်း လုပ်ငန်းစာရင်းများ ကြည့်ရှုစိစစ်ခြင်း၊ ပြင်ဆင်ရန်ပြန်ပို့ခြင်းနှင့် ဆိုင်းငံ့ခြင်း။"),
        new(CatalogPublish, "Publish Catalog", "စာရင်းများ ထုတ်ပြန်ရန်", "Approve and publish reviewed listings live to the public portal in assigned regions.", "သတ်မှတ်နယ်မြေအတွင်း စိစစ်ပြီးသော လုပ်ငန်းစာရင်းများကို အများပြည်သူမြင်ကွင်းသို့ ထုတ်ပြန်ခွင့်။"),
        new(FeaturedManage, "Manage Featured Listings", "အထူးဖော်ပြချက်များ ရွေးချယ်ရန်", "Curate featured listings across all 9 tourism categories.", "အထူးဖော်ပြမည့် လုပ်ငန်းစာရင်းများ ရွေးချယ်သတ်မှတ်ခြင်း။"),
        new(ReportsView, "View & Export Reports", "အစီရင်ခံစာများ ကြည့်ရှုထုတ်ယူရန်", "View platform status reports and export operational CSV/Excel files.", "အစီရင်ခံစာများ ကြည့်ရှုခြင်းနှင့် CSV/Excel ထုတ်ယူခြင်း။"),
        new(AuditView, "View & Export Audit Logs", "လုပ်ဆောင်မှုမှတ်တမ်း စစ်ဆေးရန်", "Inspect and export security and administrative audit logs.", "စနစ်လုံခြုံရေးနှင့် လုပ်ဆောင်မှုမှတ်တမ်းများ စစ်ဆေးထုတ်ယူခြင်း။")
    ];

    private static readonly HashSet<string> ValidCodes =
        All.Select(p => p.Code).ToHashSet(StringComparer.Ordinal);

    public static bool IsValid(string code) => ValidCodes.Contains(code);
}

public sealed record PermissionInfo(
    string Code,
    string Name,
    string NameMy,
    string Description,
    string DescriptionMy);
