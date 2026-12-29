using Idtp.Entity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Idtp.DBAccess.Configurations;

internal sealed class PropertyConfiguration : IEntityTypeConfiguration<Property>
{
    public void Configure(EntityTypeBuilder<Property> builder)
    {
        builder.ToTable("properties");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("id");
        builder.Property(p => p.OrganizationId).HasColumnName("organization_id");
        builder.Property(p => p.RegionId).HasColumnName("region_id");
        builder.Property(p => p.TownshipId).HasColumnName("township_id");

        builder.Property(p => p.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32);
        builder.Property(p => p.IsFeatured).HasColumnName("is_featured");
        builder.Property(p => p.FeaturedOrder).HasColumnName("featured_order");

        builder.Property(p => p.NameEn).HasColumnName("name_en").HasMaxLength(250).IsRequired();
        builder.Property(p => p.NameMy).HasColumnName("name_my").HasMaxLength(250).IsRequired();
        builder.Property(p => p.ShortTeaserEn).HasColumnName("short_teaser_en").HasMaxLength(250);
        builder.Property(p => p.ShortTeaserMy).HasColumnName("short_teaser_my").HasMaxLength(250);
        builder.Property(p => p.DescriptionEn).HasColumnName("description_en");
        builder.Property(p => p.DescriptionMy).HasColumnName("description_my");

        builder.Property(p => p.PropertyType).HasColumnName("property_type").HasConversion<string>().HasMaxLength(32);
        builder.Property(p => p.StarRating).HasColumnName("star_rating");
        builder.Property(p => p.BuiltYear).HasColumnName("built_year");
        builder.Property(p => p.RenovatedYear).HasColumnName("renovated_year");

        builder.Property(p => p.AddressEn).HasColumnName("address_en").HasMaxLength(500);
        builder.Property(p => p.AddressMy).HasColumnName("address_my").HasMaxLength(500);
        builder.Property(p => p.Latitude).HasColumnName("latitude").HasPrecision(9, 6);
        builder.Property(p => p.Longitude).HasColumnName("longitude").HasPrecision(9, 6);
        builder.Property(p => p.Phone).HasColumnName("phone").HasMaxLength(50);
        builder.Property(p => p.Email).HasColumnName("email").HasMaxLength(254);
        builder.Property(p => p.Website).HasColumnName("website").HasMaxLength(500);
        builder.Property(p => p.SocialLinksJson).HasColumnName("social_links_json").HasColumnType("jsonb");

        builder.Property(p => p.CheckInTime).HasColumnName("check_in_time");
        builder.Property(p => p.CheckOutTime).HasColumnName("check_out_time");
        builder.Property(p => p.Amenities).HasColumnName("amenities").HasColumnType("text[]");
        builder.Property(p => p.AccessibilityFeatures).HasColumnName("accessibility_features").HasColumnType("text[]");
        builder.Property(p => p.CancellationPolicy).HasColumnName("cancellation_policy").HasMaxLength(500);
        builder.Property(p => p.PaymentMethods).HasColumnName("payment_methods").HasColumnType("text[]");
        builder.Property(p => p.HouseRulesEn).HasColumnName("house_rules_en");
        builder.Property(p => p.HouseRulesMy).HasColumnName("house_rules_my");

        builder.Property(p => p.LogoMediaId).HasColumnName("logo_media_id");
        builder.Property(p => p.CoverMediaId).HasColumnName("cover_media_id");
        builder.Property(p => p.GalleryMediaIds).HasColumnName("gallery_media_ids").HasColumnType("uuid[]");

        builder.Property(p => p.LicenseNumber).HasColumnName("license_number").HasMaxLength(120);
        builder.Property(p => p.LicenseExpiryDate).HasColumnName("license_expiry_date");
        builder.Property(p => p.BusinessRegistrationNo).HasColumnName("business_registration_no").HasMaxLength(120);
        builder.Property(p => p.LicenseMediaId).HasColumnName("license_media_id");

        builder.Property(p => p.ReviewNote).HasColumnName("review_note").HasMaxLength(1000);
        builder.Property(p => p.SubmittedAt).HasColumnName("submitted_at");
        builder.Property(p => p.PublishedAt).HasColumnName("published_at");
        builder.Property(p => p.CreatedAt).HasColumnName("created_at");
        builder.Property(p => p.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(p => p.OrganizationId);
        builder.HasIndex(p => new { p.Status, p.RegionId });
        builder.HasIndex(p => new { p.Status, p.IsFeatured, p.FeaturedOrder });
        builder.HasIndex(p => p.Amenities).HasMethod("gin");
        builder.HasIndex(p => p.GalleryMediaIds).HasMethod("gin");

        builder.HasOne(p => p.Organization).WithMany().HasForeignKey(p => p.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Region).WithMany().HasForeignKey(p => p.RegionId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(p => p.Township).WithMany().HasForeignKey(p => p.TownshipId).OnDelete(DeleteBehavior.SetNull);
    }
}
