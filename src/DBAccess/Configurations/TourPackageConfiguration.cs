using Idtp.Entity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Idtp.DBAccess.Configurations;

internal sealed class TourPackageConfiguration : IEntityTypeConfiguration<TourPackage>
{
    public void Configure(EntityTypeBuilder<TourPackage> builder)
    {
        builder.ToTable("tour_packages");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("id");
        builder.Property(p => p.OrganizationId).HasColumnName("organization_id");
        builder.Property(p => p.OperatorProfileId).HasColumnName("operator_profile_id");
        builder.Property(p => p.RegionId).HasColumnName("region_id");
        builder.Property(p => p.TownshipId).HasColumnName("township_id");

        builder.Property(p => p.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32);
        builder.Property(p => p.IsFeatured).HasColumnName("is_featured");
        builder.Property(p => p.FeaturedOrder).HasColumnName("featured_order");

        builder.Property(p => p.PackageCode).HasColumnName("package_code").HasMaxLength(64);
        builder.Property(p => p.NameEn).HasColumnName("name_en").HasMaxLength(250).IsRequired();
        builder.Property(p => p.NameMy).HasColumnName("name_my").HasMaxLength(250).IsRequired();
        builder.Property(p => p.DescriptionEn).HasColumnName("description_en");
        builder.Property(p => p.DescriptionMy).HasColumnName("description_my");

        builder.Property(p => p.TourType).HasColumnName("tour_type").HasMaxLength(100);
        builder.Property(p => p.DepartureType).HasColumnName("departure_type").HasMaxLength(40);
        builder.Property(p => p.DurationDays).HasColumnName("duration_days");
        builder.Property(p => p.DurationNights).HasColumnName("duration_nights");
        builder.Property(p => p.PriceAmount).HasColumnName("price_amount").HasPrecision(18, 2);
        builder.Property(p => p.Currency).HasColumnName("currency").HasMaxLength(3).IsRequired();
        builder.Property(p => p.PriceBasis).HasColumnName("price_basis").HasConversion<string>().HasMaxLength(24);
        builder.Property(p => p.MinPax).HasColumnName("min_pax");
        builder.Property(p => p.MaxPax).HasColumnName("max_pax");

        builder.Property(p => p.DestinationRegionIds).HasColumnName("destination_region_ids").HasColumnType("uuid[]");
        builder.Property(p => p.AvailableLanguages).HasColumnName("available_languages").HasColumnType("text[]");
        builder.Property(p => p.ItineraryJson).HasColumnName("itinerary_json").HasColumnType("jsonb");
        builder.Property(p => p.Inclusions).HasColumnName("inclusions").HasColumnType("text[]");
        builder.Property(p => p.Exclusions).HasColumnName("exclusions").HasColumnType("text[]");

        builder.Property(p => p.CoverMediaId).HasColumnName("cover_media_id");
        builder.Property(p => p.GalleryMediaIds).HasColumnName("gallery_media_ids").HasColumnType("uuid[]");
        builder.Property(p => p.PromoVideoUrl).HasColumnName("promo_video_url").HasMaxLength(500);

        builder.Property(p => p.ReviewNote).HasColumnName("review_note").HasMaxLength(1000);
        builder.Property(p => p.SubmittedAt).HasColumnName("submitted_at");
        builder.Property(p => p.PublishedAt).HasColumnName("published_at");
        builder.Property(p => p.CreatedAt).HasColumnName("created_at");
        builder.Property(p => p.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(p => p.OrganizationId);
        builder.HasIndex(p => new { p.Status, p.RegionId });
        builder.HasIndex(p => new { p.Status, p.IsFeatured, p.FeaturedOrder });
        builder.HasIndex(p => p.DestinationRegionIds).HasMethod("gin");
        builder.HasIndex(p => p.GalleryMediaIds).HasMethod("gin");

        builder.HasOne(p => p.Organization).WithMany().HasForeignKey(p => p.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.OperatorProfile).WithMany(o => o.Packages).HasForeignKey(p => p.OperatorProfileId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(p => p.Region).WithMany().HasForeignKey(p => p.RegionId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(p => p.Township).WithMany().HasForeignKey(p => p.TownshipId).OnDelete(DeleteBehavior.SetNull);
    }
}
