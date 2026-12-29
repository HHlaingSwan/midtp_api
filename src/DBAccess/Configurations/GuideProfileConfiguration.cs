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
        builder.Property(g => g.DisplayName).HasColumnName("display_name").HasMaxLength(150);
        builder.Property(g => g.Gender).HasColumnName("gender").HasMaxLength(24);
        builder.Property(g => g.ShortBioEn).HasColumnName("short_bio_en").HasMaxLength(300);
        builder.Property(g => g.ShortBioMy).HasColumnName("short_bio_my").HasMaxLength(300);
        builder.Property(g => g.DescriptionEn).HasColumnName("description_en");
        builder.Property(g => g.DescriptionMy).HasColumnName("description_my");

        builder.Property(g => g.LicenseNumber).HasColumnName("license_number").HasMaxLength(128);
        builder.Property(g => g.LicenseType).HasColumnName("license_type").HasMaxLength(100);
        builder.Property(g => g.LicenseExpiryDate).HasColumnName("license_expiry_date");
        builder.Property(g => g.AssociationMemberships).HasColumnName("association_memberships").HasColumnType("text[]");
        builder.Property(g => g.FirstAidCertified).HasColumnName("first_aid_certified");
        builder.Property(g => g.FirstAidIssuer).HasColumnName("first_aid_issuer").HasMaxLength(200);
        builder.Property(g => g.FirstAidExpiryMonth).HasColumnName("first_aid_expiry_month").HasMaxLength(16);

        builder.Property(g => g.ExperienceYears).HasColumnName("experience_years");
        builder.Property(g => g.Phone).HasColumnName("phone").HasMaxLength(50);
        builder.Property(g => g.Email).HasColumnName("email").HasMaxLength(254);
        builder.Property(g => g.Website).HasColumnName("website").HasMaxLength(500);
        builder.Property(g => g.SocialLinksJson).HasColumnName("social_links_json").HasColumnType("jsonb");

        builder.Property(g => g.Languages).HasColumnName("languages").HasColumnType("text[]");
        builder.Property(g => g.LanguageProficienciesJson).HasColumnName("language_proficiencies_json").HasColumnType("jsonb");
        builder.Property(g => g.OtherLanguages).HasColumnName("other_languages").HasMaxLength(250);
        builder.Property(g => g.Specialties).HasColumnName("specialties").HasColumnType("text[]");
        builder.Property(g => g.OperatingRegionIds).HasColumnName("operating_region_ids").HasColumnType("uuid[]");

        builder.Property(g => g.DailyRate).HasColumnName("daily_rate").HasPrecision(18, 2);
        builder.Property(g => g.FullDayMaxHours).HasColumnName("full_day_max_hours");
        builder.Property(g => g.HalfDayRate).HasColumnName("half_day_rate").HasPrecision(18, 2);
        builder.Property(g => g.HalfDayMaxHours).HasColumnName("half_day_max_hours");
        builder.Property(g => g.OvertimeHourlyRate).HasColumnName("overtime_hourly_rate").HasPrecision(18, 2);
        builder.Property(g => g.Currency).HasColumnName("currency").HasMaxLength(3).IsRequired();
        builder.Property(g => g.FeeInclusions).HasColumnName("fee_inclusions").HasColumnType("text[]");
        builder.Property(g => g.AcceptedGroupTypes).HasColumnName("accepted_group_types").HasColumnType("text[]");
        builder.Property(g => g.PaymentMethods).HasColumnName("payment_methods").HasColumnType("text[]");
        builder.Property(g => g.ServicePackagesJson).HasColumnName("service_packages_json").HasColumnType("jsonb");

        builder.Property(g => g.CoverMediaId).HasColumnName("cover_media_id");
        builder.Property(g => g.GalleryMediaIds).HasColumnName("gallery_media_ids").HasColumnType("uuid[]");
        builder.Property(g => g.LicenseMediaId).HasColumnName("license_media_id");
        builder.Property(g => g.IntroVideoUrl).HasColumnName("intro_video_url").HasMaxLength(500);

        builder.Property(g => g.ReviewNote).HasColumnName("review_note").HasMaxLength(1000);
        builder.Property(g => g.SubmittedAt).HasColumnName("submitted_at");
        builder.Property(g => g.PublishedAt).HasColumnName("published_at");
        builder.Property(g => g.CreatedAt).HasColumnName("created_at");
        builder.Property(g => g.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(g => g.OrganizationId);
        builder.HasIndex(g => new { g.Status, g.RegionId });
        builder.HasIndex(g => new { g.Status, g.IsFeatured, g.FeaturedOrder });
        builder.HasIndex(g => g.Languages).HasMethod("gin");
        builder.HasIndex(g => g.OperatingRegionIds).HasMethod("gin");
        builder.HasIndex(g => g.GalleryMediaIds).HasMethod("gin");

        builder.HasOne(g => g.Organization).WithMany().HasForeignKey(g => g.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(g => g.Region).WithMany().HasForeignKey(g => g.RegionId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(g => g.Township).WithMany().HasForeignKey(g => g.TownshipId).OnDelete(DeleteBehavior.SetNull);
    }
}
