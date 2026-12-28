using Idtp.Entity.Common;
using Idtp.Entity.Entities;
using Idtp.Service.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Idtp.DBAccess.Context;

internal sealed class AppDbContext(
    DbContextOptions<AppDbContext> options,
    IClock clock) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<Region> Regions => Set<Region>();
    public DbSet<Nationality> Nationalities => Set<Nationality>();
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<OrganizationMember> OrganizationMembers => Set<OrganizationMember>();
    public DbSet<MediaFile> MediaFiles => Set<MediaFile>();
    public DbSet<CatalogOption> CatalogOptions => Set<CatalogOption>();
    public DbSet<Property> Properties => Set<Property>();
    public DbSet<RoomType> RoomTypes => Set<RoomType>();
    public DbSet<TourOperatorProfile> TourOperatorProfiles => Set<TourOperatorProfile>();
    public DbSet<TourPackage> TourPackages => Set<TourPackage>();
    public DbSet<GuideProfile> GuideProfiles => Set<GuideProfile>();
    public DbSet<DiningListing> DiningListings => Set<DiningListing>();
    public DbSet<WellnessListing> WellnessListings => Set<WellnessListing>();
    public DbSet<NightlifeListing> NightlifeListings => Set<NightlifeListing>();
    public DbSet<GroundTransportListing> GroundTransportListings => Set<GroundTransportListing>();
    public DbSet<RetailListing> RetailListings => Set<RetailListing>();
    public DbSet<EventOrganizerListing> EventOrganizerListings => Set<EventOrganizerListing>();
    public DbSet<RegionalTip> RegionalTips => Set<RegionalTip>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<Enquiry> Enquiries => Set<Enquiry>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
    public DbSet<EmailOutboxMessage> EmailOutboxMessages => Set<EmailOutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(IVersionedEntity).IsAssignableFrom(entityType.ClrType))
            {
                modelBuilder.Entity(entityType.ClrType)
                    .Property(nameof(IVersionedEntity.Version))
                    .IsRowVersion();
            }
        }
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow;

        foreach (var entry in ChangeTracker.Entries<IAuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Entity.CreatedAt == default)
                {
                    entry.Entity.CreatedAt = now;
                }
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
