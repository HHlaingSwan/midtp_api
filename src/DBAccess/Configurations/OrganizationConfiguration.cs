using Idtp.Entity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Idtp.DBAccess.Configurations;

internal sealed class OrganizationConfiguration : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> builder)
    {
        builder.ToTable("organizations");

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).HasColumnName("id");

        builder.Property(o => o.Category)
            .HasColumnName("category")
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(o => o.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(o => o.LegalNameEn).HasColumnName("legal_name_en").HasMaxLength(250).IsRequired();
        builder.Property(o => o.LegalNameMy).HasColumnName("legal_name_my").HasMaxLength(250).IsRequired();
        builder.Property(o => o.DisplayNameEn).HasColumnName("display_name_en").HasMaxLength(250);
        builder.Property(o => o.DisplayNameMy).HasColumnName("display_name_my").HasMaxLength(250);
        builder.Property(o => o.YearEstablished).HasColumnName("year_established");

        builder.Property(o => o.RegionId).HasColumnName("region_id");
        builder.Property(o => o.TownshipId).HasColumnName("township_id");
        builder.Property(o => o.AddressEn).HasColumnName("address_en").HasMaxLength(500);
        builder.Property(o => o.AddressMy).HasColumnName("address_my").HasMaxLength(500);
        builder.Property(o => o.Phone).HasColumnName("phone").HasMaxLength(50);
        builder.Property(o => o.Email).HasColumnName("email").HasMaxLength(254);
        builder.Property(o => o.Website).HasColumnName("website").HasMaxLength(500);
        builder.Property(o => o.SocialLinksJson).HasColumnName("social_links_json").HasColumnType("jsonb");
        builder.Property(o => o.LogoMediaId).HasColumnName("logo_media_id");

        builder.Property(o => o.LicenseNumber).HasColumnName("license_number").HasMaxLength(128);
        builder.Property(o => o.CredentialsJson).HasColumnName("credentials_json").HasColumnType("jsonb");
        builder.Property(o => o.ManualBookingEnabled).HasColumnName("manual_booking_enabled");
        builder.Property(o => o.BookingPolicyJson).HasColumnName("booking_policy_json").HasColumnType("jsonb");

        builder.Property(o => o.CreatedByUserId).HasColumnName("created_by_user_id");
        builder.Property(o => o.ApprovedByUserId).HasColumnName("approved_by_user_id");
        builder.Property(o => o.ApprovedAt).HasColumnName("approved_at");
        builder.Property(o => o.CreatedAt).HasColumnName("created_at");
        builder.Property(o => o.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(o => new { o.Category, o.Status });
        builder.HasIndex(o => o.RegionId);

        builder.HasOne(o => o.Region)
            .WithMany()
            .HasForeignKey(o => o.RegionId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(o => o.Township)
            .WithMany()
            .HasForeignKey(o => o.TownshipId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
