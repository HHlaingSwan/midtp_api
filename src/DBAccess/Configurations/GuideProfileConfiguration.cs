using Idtp.Entity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Idtp.DBAccess.Configurations;

internal sealed class GuideProfileConfiguration : IEntityTypeConfiguration<GuideProfile>
{
    public void Configure(EntityTypeBuilder<GuideProfile> builder)
    {
        builder.ToTable("guide_profiles");

        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).HasColumnName("id");
        builder.Property(g => g.OrganizationId).HasColumnName("organization_id");
        builder.Property(g => g.RegionId).HasColumnName("region_id");
        builder.Property(g => g.TownshipId).HasColumnName("township_id");

        builder.Property(g => g.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32);
        builder.Property(g => g.IsFeatured).HasColumnName("is_featured");
        builder.Property(g => g.FeaturedOrder).HasColumnName("featured_order");

        builder.Property(g => g.NameEn).HasColumnName("name_en").HasMaxLength(250).IsRequired();
        builder.Property(g => g.NameMy).HasColumnName("name_my").HasMaxLength(250).IsRequired();
        builder.Property(g => g.DescriptionEn).HasColumnName("description_en");
        builder.Property(g => g.DescriptionMy).HasColumnName("description_my");

        builder.Property(g => g.LicenseNumber).HasColumnName("license_number").HasMaxLength(128);
        builder.Property(g => g.LicenseType).HasColumnName("license_type").HasMaxLength(100);
        builder.Property(g => g.ExperienceYears).HasColumnName("experience_years");
        builder.Property(g => g.Phone).HasColumnName("phone").HasMaxLength(50);
        builder.Property(g => g.Email).HasColumnName("email").HasMaxLength(254);
        builder.Property(g => g.Website).HasColumnName("website").HasMaxLength(500);
        builder.Property(g => g.SocialLinksJson).HasColumnName("social_links_json").HasColumnType("jsonb");

        builder.Property(g => g.Languages).HasColumnName("languages").HasColumnType("text[]");
        builder.Property(g => g.Specialties).HasColumnName("specialties").HasColumnType("text[]");
        builder.Property(g => g.OperatingRegionIds).HasColumnName("operating_region_ids").HasColumnType("uuid[]");

        builder.Property(g => g.DailyRate).HasColumnName("daily_rate").HasPrecision(18, 2);
        builder.Property(g => g.HalfDayRate).HasColumnName("half_day_rate").HasPrecision(18, 2);
        builder.Property(g => g.Currency).HasColumnName("currency").HasMaxLength(3).IsRequired();
        builder.Property(g => g.ServicePackagesJson).HasColumnName("service_packages_json").HasColumnType("jsonb");

        builder.Property(g => g.CoverMediaId).HasColumnName("cover_media_id");
        builder.Property(g => g.GalleryMediaIds).HasColumnName("gallery_media_ids").HasColumnType("uuid[]");

        builder.Property(g => g.ReviewNote).HasColumnName("review_note").HasMaxLength(1000);
        builder.Property(g => g.SubmittedAt).HasColumnName("submitted_at");
        builder.Property(g => g.PublishedAt).HasColumnName("published_at");
        builder.Property(g => g.CreatedAt).HasColumnName("created_at");
        builder.Property(g => g.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(g => g.OrganizationId);
        builder.HasIndex(g => new { g.Status, g.RegionId });
        builder.HasIndex(g => new { g.Status, g.IsFeatured, g.FeaturedOrder });

        builder.HasOne(g => g.Organization).WithMany().HasForeignKey(g => g.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(g => g.Region).WithMany().HasForeignKey(g => g.RegionId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(g => g.Township).WithMany().HasForeignKey(g => g.TownshipId).OnDelete(DeleteBehavior.SetNull);
    }
}
