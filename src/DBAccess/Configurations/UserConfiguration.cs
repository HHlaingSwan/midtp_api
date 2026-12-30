using Idtp.Entity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Idtp.DBAccess.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");

        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id).HasColumnName("id");

        builder.Property(u => u.Email).HasColumnName("email").HasMaxLength(254);
        builder.Property(u => u.Phone).HasColumnName("phone").HasMaxLength(32);
        builder.Property(u => u.PasswordHash).HasColumnName("password_hash").HasMaxLength(512);
        builder.Property(u => u.GoogleId).HasColumnName("google_id").HasMaxLength(128);
        builder.Property(u => u.DisplayName).HasColumnName("display_name").HasMaxLength(200);

        builder.Property(u => u.Audience)
            .HasColumnName("audience")
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(u => u.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(u => u.IsSuperAdmin).HasColumnName("is_super_admin");
        builder.Property(u => u.Permissions).HasColumnName("permissions").HasColumnType("text[]");

        builder.Property(u => u.EmailVerified).HasColumnName("email_verified");
        builder.Property(u => u.PhoneVerified).HasColumnName("phone_verified");
        builder.Property(u => u.Locale).HasColumnName("locale").HasMaxLength(8).IsRequired();
        builder.Property(u => u.NationalityCode).HasColumnName("nationality_code").HasMaxLength(2);
        builder.Property(u => u.RegionId).HasColumnName("region_id");
        builder.Property(u => u.AssignedRegionIds)
            .HasColumnName("assigned_region_ids")
            .HasColumnType("uuid[]")
            .HasDefaultValueSql("'{}'::uuid[]");
        builder.Property(u => u.AssignedCategories)
            .HasColumnName("assigned_categories")
            .HasColumnType("text[]")
            .HasDefaultValueSql("'{}'::text[]");
        builder.Property(u => u.Address).HasColumnName("address").HasMaxLength(500);

        builder.Property(u => u.FailedLoginCount).HasColumnName("failed_login_count");
        builder.Property(u => u.LockedUntil).HasColumnName("locked_until");
        builder.Property(u => u.LastLoginAt).HasColumnName("last_login_at");

        builder.Property(u => u.VerificationTokenHash).HasColumnName("verification_token_hash").HasMaxLength(128);
        builder.Property(u => u.VerificationExpiresAt).HasColumnName("verification_expires_at");
        builder.Property(u => u.ResetTokenHash).HasColumnName("reset_token_hash").HasMaxLength(128);
        builder.Property(u => u.ResetExpiresAt).HasColumnName("reset_expires_at");

        builder.Property(u => u.CreatedAt).HasColumnName("created_at");
        builder.Property(u => u.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(u => u.Email)
            .IsUnique()
            .HasFilter("email IS NOT NULL");

        builder.HasIndex(u => u.Phone)
            .IsUnique()
            .HasFilter("phone IS NOT NULL");

        builder.HasIndex(u => u.GoogleId)
            .IsUnique()
            .HasFilter("google_id IS NOT NULL");

        builder.HasIndex(u => new { u.Audience, u.Status });

        builder.HasOne<Region>()
            .WithMany()
            .HasForeignKey(u => u.RegionId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
