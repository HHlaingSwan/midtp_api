using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Idtp.DBAccess.Seeding;

public static class RbacSeeder
{
    public static async Task SeedAsync(
        IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);

        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var clock = scope.ServiceProvider.GetRequiredService<IClock>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(RbacSeeder));

        var now = clock.UtcNow;

        var existingPermCodes = (await db.Permissions
            .Select(p => p.Code)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.Ordinal);

        var sortOrder = 1;
        var permissionsToAdd = new List<Permission>();

        foreach (var p in PlatformPermissions.All)
        {
            if (!existingPermCodes.Contains(p.Code))
            {
                permissionsToAdd.Add(new Permission
                {
                    Code = p.Code,
                    Scope = PermissionScopes.Platform,
                    NameEn = p.Name,
                    NameMy = p.NameMy,
                    DescriptionEn = p.Description,
                    DescriptionMy = p.DescriptionMy,
                    SortOrder = sortOrder,
                    CreatedAt = now
                });
            }
            sortOrder++;
        }

        (string Code, string NameEn, string NameMy, string DescEn, string DescMy)[] orgPermissions =
        [
            (OrganizationPermissions.CatalogEdit, "Create & Edit Listings", "စာရင်းများ ရေးသားပြင်ဆင်ရန်", "Create and edit draft business listings.", "လုပ်ငန်းစာရင်း မူကြမ်းများ ရေးသားပြင်ဆင်ခြင်း။"),
            (OrganizationPermissions.CatalogSubmit, "Submit & Withdraw Listings", "စာရင်းများ တင်ပြ/ရုပ်သိမ်းရန်", "Submit listings for Ministry approval or withdraw them.", "လုပ်ငန်းစာရင်းများ အတည်ပြုရန် တင်ပြခြင်းနှင့် ရုပ်သိမ်းခြင်း။"),
            (OrganizationPermissions.BookingReview, "Review Bookings & Enquiries", "ဘွတ်ကင်နှင့် မေးမြန်းချက် စိစစ်ရန်", "Claim, confirm, decline bookings and reply to traveler enquiries.", "ဘွတ်ကင်များ အတည်ပြု/ငြင်းပယ်ခြင်းနှင့် မေးမြန်းချက် ပြန်ကြားခြင်း။"),
            (OrganizationPermissions.MembersManage, "Manage Business Staff", "လုပ်ငန်းဝန်ထမ်း စီမံရန်", "Invite, update, and revoke business team members.", "လုပ်ငန်းဝန်ထမ်းများ ဖိတ်ကြားခြင်းနှင့် စီမံခြင်း။"),
            (OrganizationPermissions.MediaManage, "Manage Photos & Documents", "ဓာတ်ပုံနှင့် စာရွက်စာတမ်း စီမံရန်", "Upload and manage business photos and license documents.", "ဓာတ်ပုံများနှင့် လိုင်စင်စာရွက်စာတမ်းများ တင်သွင်းစီမံခြင်း။"),
            (OrganizationPermissions.AnalyticsView, "View Business Reports", "လုပ်ငန်း အစီရင်ခံစာ ကြည့်ရှုရန်", "View and export listing and regional performance reports for the business.", "လုပ်ငန်း၏ စာရင်းနှင့် ဒေသအလိုက် အစီရင်ခံစာများ ကြည့်ရှုထုတ်ယူခြင်း။")
        ];

        foreach (var op in orgPermissions)
        {
            if (!existingPermCodes.Contains(op.Code))
            {
                permissionsToAdd.Add(new Permission
                {
                    Code = op.Code,
                    Scope = PermissionScopes.Organization,
                    NameEn = op.NameEn,
                    NameMy = op.NameMy,
                    DescriptionEn = op.DescEn,
                    DescriptionMy = op.DescMy,
                    SortOrder = sortOrder,
                    CreatedAt = now
                });
            }
            sortOrder++;
        }

        if (permissionsToAdd.Count > 0)
        {
            await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
            db.Permissions.AddRange(permissionsToAdd);
            await db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            logger.LogInformation("Seeded {Count} RBAC permission definitions.", permissionsToAdd.Count);
        }

        if (await db.Roles.AnyAsync(cancellationToken))
        {
            var adminRole = await db.Roles
                .Include(r => r.RolePermissions)
                .FirstOrDefaultAsync(r => r.Code == "platform-administrator", cancellationToken);

            if (adminRole is not null && adminRole.RolePermissions.All(rp => rp.PermissionCode != PlatformPermissions.CatalogPublish))
            {
                db.RolePermissions.Add(new RolePermission
                {
                    RoleId = adminRole.Id,
                    PermissionCode = PlatformPermissions.CatalogPublish
                });
                await db.SaveChangesAsync(cancellationToken);
            }

            return;
        }

        (string Code, string NameEn, string NameMy, string DescEn, string DescMy, string[] Perms)[] defaultRoles =
        [
            (
                "platform-administrator",
                "Platform Administrator",
                "ပလပ်ဖောင်း စီမံခန့်ခွဲရေးမှူး",
                "Full administrative access across users, roles, organizations, catalog, geography, reports, and audit.",
                "အသုံးပြုသူ၊ ရာထူး၊ လုပ်ငန်း၊ စာရင်း၊ နယ်မြေနှင့် အစီရင်ခံစာ အားလုံး စီမံခန့်ခွဲခွင့်။",
                PlatformPermissions.All.Select(p => p.Code).ToArray()
            ),
            (
                "catalog-editorial-reviewer",
                "Catalog & Editorial Reviewer",
                "စာရင်းနှင့် အထူးဖော်ပြချက် စိစစ်ရေးမှူး",
                "Reviews submitted tourism listings, manages regional tips, and curates featured destinations.",
                "တင်ပြလာသော လုပ်ငန်းစာရင်းများ စိစစ်အတည်ပြုခြင်းနှင့် အထူးဖော်ပြချက် ရွေးချယ်ခြင်း။",
                [PlatformPermissions.CatalogReview, PlatformPermissions.CatalogPublish, PlatformPermissions.FeaturedManage, PlatformPermissions.GeographyManage]
            ),
            (
                "business-verification-officer",
                "Business Verification Officer",
                "လုပ်ငန်း စိစစ်အတည်ပြုရေး အရာရှိ",
                "Onboards, verifies, and governs registered tourism business organizations.",
                "ခရီးသွားလုပ်ငန်းများ မှတ်ပုံတင်စိစစ်ခြင်းနှင့် အတည်ပြုပေးခြင်း။",
                [PlatformPermissions.OrganizationsManage, PlatformPermissions.ReportsView]
            ),
            (
                "reports-audit-officer",
                "Reports & Audit Officer",
                "အစီရင်ခံစာနှင့် စာရင်းစစ် အရာရှိ",
                "Read-only access to operational reports, CSV/Excel exports, and security audit logs.",
                "အစီရင်ခံစာများ ထုတ်ယူကြည့်ရှုခြင်းနှင့် လုပ်ဆောင်မှုမှတ်တမ်း စစ်ဆေးခြင်း။",
                [PlatformPermissions.ReportsView, PlatformPermissions.AuditView]
            )
        ];

        var rolesToAdd = new List<Role>(defaultRoles.Length);
        var rolePermsToAdd = new List<RolePermission>();

        foreach (var def in defaultRoles)
        {
            var roleId = Guid.NewGuid();
            rolesToAdd.Add(new Role
            {
                Id = roleId,
                Code = def.Code,
                Scope = PermissionScopes.Platform,
                NameEn = def.NameEn,
                NameMy = def.NameMy,
                DescriptionEn = def.DescEn,
                DescriptionMy = def.DescMy,
                IsSystem = true,
                IsActive = true,
                CreatedAt = now
            });

            foreach (var permCode in def.Perms)
            {
                rolePermsToAdd.Add(new RolePermission
                {
                    RoleId = roleId,
                    PermissionCode = permCode
                });
            }
        }

        await using (var roleTx = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            db.Roles.AddRange(rolesToAdd);
            db.RolePermissions.AddRange(rolePermsToAdd);
            await db.SaveChangesAsync(cancellationToken);
            await roleTx.CommitAsync(cancellationToken);
        }
        logger.LogInformation("Seeded {Count} default platform RBAC roles.", defaultRoles.Length);
    }
}
