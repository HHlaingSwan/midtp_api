using Idtp.Entity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Idtp.DBAccess.Configurations;

internal sealed class TourOperatorProfileConfiguration : IEntityTypeConfiguration<TourOperatorProfile>
{
    public void Configure(EntityTypeBuilder<TourOperatorProfile> builder)
    {
        builder.ToTable("tour_operator_profiles");

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasColumnName("id");
        builder.Property(t => t.OrganizationId).HasColumnName("organization_id");
        builder.Property(t => t.RegionId).HasColumnName("region_id");
        builder.Property(t => t.TownshipId).HasColumnName("township_id");

        builder.Property(t => t.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32);
        builder.Property(t => t.IsFeatured).HasColumnName("is_featured");
        builder.Property(t => t.FeaturedOrder).HasColumnName("featured_order");

        builder.Property(t => t.NameEn).HasColumnName("name_en").HasMaxLength(250).IsRequired();
        builder.Property(t => t.NameMy).HasColumnName("name_my").HasMaxLength(250).IsRequired();
        builder.Property(t => t.RegisteredNameEn).HasColumnName("registered_name_en").HasMaxLength(250);
        builder.Property(t => t.RegisteredNameMy).HasColumnName("registered_name_my").HasMaxLength(250);
        builder.Property(t => t.YearEstablished).HasColumnName("year_established");
        builder.Property(t => t.OperatorCategories).HasColumnName("operator_categories").HasColumnType("text[]");
        builder.Property(t => t.OverviewEn).HasColumnName("overview_en").HasMaxLength(300);
        builder.Property(t => t.OverviewMy).HasColumnName("overview_my").HasMaxLength(300);
        builder.Property(t => t.DescriptionEn).HasColumnName("description_en");
        builder.Property(t => t.DescriptionMy).HasColumnName("description_my");

        builder.Property(t => t.LicenseNumber).HasColumnName("license_number").HasMaxLength(128);
        builder.Property(t => t.LicenseExpiryDate).HasColumnName("license_expiry_date");
        builder.Property(t => t.DicaRegistrationNumber).HasColumnName("dica_registration_number").HasMaxLength(128);
        builder.Property(t => t.DicaExpiryDate).HasColumnName("dica_expiry_date");
        builder.Property(t => t.AssociationMemberships).HasColumnName("association_memberships").HasColumnType("text[]");
        builder.Property(t => t.OtherAssociations).HasColumnName("other_associations").HasMaxLength(500);
        builder.Property(t => t.HasPublicLiabilityInsurance).HasColumnName("has_public_liability_insurance");
        builder.Property(t => t.HasTravelAccidentInsurance).HasColumnName("has_travel_accident_insurance");

        builder.Property(t => t.AddressEn).HasColumnName("address_en").HasMaxLength(500);
        builder.Property(t => t.AddressMy).HasColumnName("address_my").HasMaxLength(500);
        builder.Property(t => t.Latitude).HasColumnName("latitude").HasPrecision(9, 6);
        builder.Property(t => t.Longitude).HasColumnName("longitude").HasPrecision(9, 6);
        builder.Property(t => t.Phone).HasColumnName("phone").HasMaxLength(50);
        builder.Property(t => t.Email).HasColumnName("email").HasMaxLength(254);
        builder.Property(t => t.SupportEmail).HasColumnName("support_email").HasMaxLength(254);
        builder.Property(t => t.Website).HasColumnName("website").HasMaxLength(500);
        builder.Property(t => t.SocialLinksJson).HasColumnName("social_links_json").HasColumnType("jsonb");

        builder.Property(t => t.OperatingRegionIds).HasColumnName("operating_region_ids").HasColumnType("uuid[]");
        builder.Property(t => t.Languages).HasColumnName("languages").HasColumnType("text[]");
        builder.Property(t => t.Specialties).HasColumnName("specialties").HasColumnType("text[]");
        builder.Property(t => t.ServiceOfferings).HasColumnName("service_offerings").HasColumnType("text[]");

        builder.Property(t => t.DepositPercentage).HasColumnName("deposit_percentage");
        builder.Property(t => t.CancellationPolicy).HasColumnName("cancellation_policy").HasMaxLength(64);
        builder.Property(t => t.PaymentMethods).HasColumnName("payment_methods").HasColumnType("text[]");

        builder.Property(t => t.LogoMediaId).HasColumnName("logo_media_id");
        builder.Property(t => t.CoverMediaId).HasColumnName("cover_media_id");
        builder.Property(t => t.GalleryMediaIds).HasColumnName("gallery_media_ids").HasColumnType("uuid[]");
        builder.Property(t => t.PromoVideoUrl).HasColumnName("promo_video_url").HasMaxLength(500);
        builder.Property(t => t.RegionalLicenseMediaId).HasColumnName("regional_license_media_id");
        builder.Property(t => t.UmtaLicenseMediaId).HasColumnName("umta_license_media_id");
        builder.Property(t => t.MinistryLicenseMediaId).HasColumnName("ministry_license_media_id");
        builder.Property(t => t.DicaLicenseMediaId).HasColumnName("dica_license_media_id");
        builder.Property(t => t.UmtaMemberCardMediaId).HasColumnName("umta_member_card_media_id");

        builder.Property(t => t.ReviewNote).HasColumnName("review_note").HasMaxLength(1000);
        builder.Property(t => t.SubmittedAt).HasColumnName("submitted_at");
        builder.Property(t => t.PublishedAt).HasColumnName("published_at");
        builder.Property(t => t.CreatedAt).HasColumnName("created_at");
        builder.Property(t => t.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(t => t.OrganizationId).IsUnique();
        builder.HasIndex(t => new { t.Status, t.RegionId });
        builder.HasIndex(t => new { t.Status, t.IsFeatured, t.FeaturedOrder });
        builder.HasIndex(t => t.OperatingRegionIds).HasMethod("gin");
        builder.HasIndex(t => t.GalleryMediaIds).HasMethod("gin");

        builder.HasOne(t => t.Organization).WithMany().HasForeignKey(t => t.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(t => t.Region).WithMany().HasForeignKey(t => t.RegionId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(t => t.Township).WithMany().HasForeignKey(t => t.TownshipId).OnDelete(DeleteBehavior.SetNull);
    }
}
