using Idtp.Entity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Idtp.DBAccess.Configurations;

internal sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("permissions");

        builder.HasKey(p => p.Code);
        builder.Property(p => p.Code).HasColumnName("code").HasMaxLength(64);
        builder.Property(p => p.Scope).HasColumnName("scope").HasMaxLength(32).IsRequired();
        builder.Property(p => p.NameEn).HasColumnName("name_en").HasMaxLength(160).IsRequired();
        builder.Property(p => p.NameMy).HasColumnName("name_my").HasMaxLength(200).IsRequired();
        builder.Property(p => p.DescriptionEn).HasColumnName("description_en").HasMaxLength(500);
        builder.Property(p => p.DescriptionMy).HasColumnName("description_my").HasMaxLength(500);
        builder.Property(p => p.SortOrder).HasColumnName("sort_order");
        builder.Property(p => p.CreatedAt).HasColumnName("created_at");

        builder.HasIndex(p => new { p.Scope, p.SortOrder });
    }
}

internal sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("roles");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("id");
        builder.Property(r => r.Code).HasColumnName("code").HasMaxLength(64).IsRequired();
        builder.Property(r => r.Scope).HasColumnName("scope").HasMaxLength(32).IsRequired();
        builder.Property(r => r.NameEn).HasColumnName("name_en").HasMaxLength(160).IsRequired();
        builder.Property(r => r.NameMy).HasColumnName("name_my").HasMaxLength(200).IsRequired();
        builder.Property(r => r.DescriptionEn).HasColumnName("description_en").HasMaxLength(500);
        builder.Property(r => r.DescriptionMy).HasColumnName("description_my").HasMaxLength(500);
        builder.Property(r => r.IsSystem).HasColumnName("is_system");
        builder.Property(r => r.IsActive).HasColumnName("is_active");
        builder.Property(r => r.CreatedAt).HasColumnName("created_at");
        builder.Property(r => r.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(r => r.Code).IsUnique();
        builder.HasIndex(r => new { r.Scope, r.IsActive });
    }
}

internal sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.ToTable("role_permissions");

        builder.HasKey(rp => new { rp.RoleId, rp.PermissionCode });
        builder.Property(rp => rp.RoleId).HasColumnName("role_id");
        builder.Property(rp => rp.PermissionCode).HasColumnName("permission_code").HasMaxLength(64);

        builder.HasOne(rp => rp.Role)
            .WithMany(r => r.RolePermissions)
            .HasForeignKey(rp => rp.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(rp => rp.Permission)
            .WithMany(p => p.RolePermissions)
            .HasForeignKey(rp => rp.PermissionCode)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder.ToTable("user_roles");

        builder.HasKey(ur => new { ur.UserId, ur.RoleId });
        builder.Property(ur => ur.UserId).HasColumnName("user_id");
        builder.Property(ur => ur.RoleId).HasColumnName("role_id");
        builder.Property(ur => ur.AssignedByUserId).HasColumnName("assigned_by_user_id");
        builder.Property(ur => ur.CreatedAt).HasColumnName("created_at");

        builder.HasIndex(ur => ur.RoleId);

        builder.HasOne(ur => ur.User)
            .WithMany(u => u.UserRoles)
            .HasForeignKey(ur => ur.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ur => ur.Role)
            .WithMany(r => r.UserRoles)
            .HasForeignKey(ur => ur.RoleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
