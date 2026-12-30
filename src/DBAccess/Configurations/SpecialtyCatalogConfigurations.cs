using Idtp.Entity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Idtp.DBAccess.Configurations;

internal sealed class SpecialtyCatalogConfigurations :
    IEntityTypeConfiguration<DiningListing>,
    IEntityTypeConfiguration<WellnessListing>,
    IEntityTypeConfiguration<NightlifeListing>,
    IEntityTypeConfiguration<GroundTransportListing>,
    IEntityTypeConfiguration<RetailListing>,
    IEntityTypeConfiguration<EventOrganizerListing>,
    IEntityTypeConfiguration<RegionalTip>
{
    public void Configure(EntityTypeBuilder<DiningListing> b)
    {
        b.ToTable("dining_listings");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.OrganizationId).HasColumnName("organization_id");
        b.Property(x => x.RegionId).HasColumnName("region_id");
        b.Property(x => x.TownshipId).HasColumnName("township_id");
        b.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.IsFeatured).HasColumnName("is_featured");
        b.Property(x => x.FeaturedOrder).HasColumnName("featured_order");
        b.Property(x => x.NameEn).HasColumnName("name_en").HasMaxLength(250).IsRequired();
        b.Property(x => x.NameMy).HasColumnName("name_my").HasMaxLength(250).IsRequired();
        b.Property(x => x.EstablishmentCategory).HasColumnName("establishment_category").HasMaxLength(64);
        b.Property(x => x.ShortTeaserEn).HasColumnName("short_teaser_en").HasMaxLength(250);
        b.Property(x => x.ShortTeaserMy).HasColumnName("short_teaser_my").HasMaxLength(250);
        b.Property(x => x.DescriptionEn).HasColumnName("description_en");
        b.Property(x => x.DescriptionMy).HasColumnName("description_my");
        b.Property(x => x.CuisineTypes).HasColumnName("cuisine_types").HasColumnType("text[]");
        b.Property(x => x.MealTypes).HasColumnName("meal_types").HasColumnType("text[]");
        b.Property(x => x.DietaryOptions).HasColumnName("dietary_options").HasColumnType("text[]");
        b.Property(x => x.Amenities).HasColumnName("amenities").HasColumnType("text[]");
        b.Property(x => x.PaymentMethods).HasColumnName("payment_methods").HasColumnType("text[]");
        b.Property(x => x.PriceLevel).HasColumnName("price_level").HasMaxLength(32);
        b.Property(x => x.SeatingCapacity).HasColumnName("seating_capacity");
        b.Property(x => x.HasPrivateDiningRooms).HasColumnName("has_private_dining_rooms");
        b.Property(x => x.PrivateDiningRoomCount).HasColumnName("private_dining_room_count");
        b.Property(x => x.ReservationPolicy).HasColumnName("reservation_policy").HasMaxLength(64);
        b.Property(x => x.ReservationAvailable).HasColumnName("reservation_available");
        b.Property(x => x.OpeningHoursJson).HasColumnName("opening_hours_json").HasColumnType("jsonb");
        b.Property(x => x.AddressEn).HasColumnName("address_en").HasMaxLength(500);
        b.Property(x => x.AddressMy).HasColumnName("address_my").HasMaxLength(500);
        b.Property(x => x.Latitude).HasColumnName("latitude").HasPrecision(9, 6);
        b.Property(x => x.Longitude).HasColumnName("longitude").HasPrecision(9, 6);
        b.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(50);
        b.Property(x => x.Email).HasColumnName("email").HasMaxLength(254);
        b.Property(x => x.Website).HasColumnName("website").HasMaxLength(500);
        b.Property(x => x.LicenseNumber).HasColumnName("license_number").HasMaxLength(120);
        b.Property(x => x.LicenseExpiryDate).HasColumnName("license_expiry_date");
        b.Property(x => x.LogoMediaId).HasColumnName("logo_media_id");
        b.Property(x => x.CoverMediaId).HasColumnName("cover_media_id");
        b.Property(x => x.LicenseMediaId).HasColumnName("license_media_id");
        b.Property(x => x.InteriorMediaIds).HasColumnName("interior_media_ids").HasColumnType("uuid[]");
        b.Property(x => x.DishMediaIds).HasColumnName("dish_media_ids").HasColumnType("uuid[]");
        b.Property(x => x.MenuMediaIds).HasColumnName("menu_media_ids").HasColumnType("uuid[]");
        b.Property(x => x.GalleryMediaIds).HasColumnName("gallery_media_ids").HasColumnType("uuid[]");
        b.Property(x => x.ReviewNote).HasColumnName("review_note").HasMaxLength(1000);
        b.Property(x => x.SubmittedAt).HasColumnName("submitted_at");
        b.Property(x => x.PublishedAt).HasColumnName("published_at");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        b.HasIndex(x => x.OrganizationId);
        b.HasIndex(x => new { x.Status, x.RegionId });
        b.HasIndex(x => new { x.Status, x.IsFeatured, x.FeaturedOrder });
        b.HasIndex(x => x.CuisineTypes).HasMethod("gin");
        b.HasIndex(x => x.Amenities).HasMethod("gin");
        b.HasIndex(x => x.InteriorMediaIds).HasMethod("gin");
        b.HasIndex(x => x.DishMediaIds).HasMethod("gin");
        b.HasIndex(x => x.MenuMediaIds).HasMethod("gin");
        b.HasIndex(x => x.GalleryMediaIds).HasMethod("gin");
        b.HasOne(x => x.Organization).WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Region).WithMany().HasForeignKey(x => x.RegionId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne(x => x.Township).WithMany().HasForeignKey(x => x.TownshipId).OnDelete(DeleteBehavior.SetNull);
    }

    public void Configure(EntityTypeBuilder<WellnessListing> b)
    {
        b.ToTable("wellness_listings");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.OrganizationId).HasColumnName("organization_id");
        b.Property(x => x.RegionId).HasColumnName("region_id");
        b.Property(x => x.TownshipId).HasColumnName("township_id");
        b.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.IsFeatured).HasColumnName("is_featured");
        b.Property(x => x.FeaturedOrder).HasColumnName("featured_order");
        b.Property(x => x.NameEn).HasColumnName("name_en").HasMaxLength(250).IsRequired();
        b.Property(x => x.NameMy).HasColumnName("name_my").HasMaxLength(250).IsRequired();
        b.Property(x => x.DescriptionEn).HasColumnName("description_en");
        b.Property(x => x.DescriptionMy).HasColumnName("description_my");
        b.Property(x => x.WellnessCategory).HasColumnName("wellness_category").HasMaxLength(64);
        b.Property(x => x.Facilities).HasColumnName("facilities").HasColumnType("text[]");
        b.Property(x => x.ServicesJson).HasColumnName("services_json").HasColumnType("jsonb");
        b.Property(x => x.OpeningHoursJson).HasColumnName("opening_hours_json").HasColumnType("jsonb");
        b.Property(x => x.StartingPrice).HasColumnName("starting_price").HasPrecision(18, 2);
        b.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(3).IsRequired();
        b.Property(x => x.AddressEn).HasColumnName("address_en").HasMaxLength(500);
        b.Property(x => x.AddressMy).HasColumnName("address_my").HasMaxLength(500);
        b.Property(x => x.Latitude).HasColumnName("latitude").HasPrecision(9, 6);
        b.Property(x => x.Longitude).HasColumnName("longitude").HasPrecision(9, 6);
        b.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(50);
        b.Property(x => x.Email).HasColumnName("email").HasMaxLength(254);
        b.Property(x => x.Website).HasColumnName("website").HasMaxLength(500);
        b.Property(x => x.CoverMediaId).HasColumnName("cover_media_id");
        b.Property(x => x.GalleryMediaIds).HasColumnName("gallery_media_ids").HasColumnType("uuid[]");
        b.Property(x => x.ReviewNote).HasColumnName("review_note").HasMaxLength(1000);
        b.Property(x => x.SubmittedAt).HasColumnName("submitted_at");
        b.Property(x => x.PublishedAt).HasColumnName("published_at");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        b.HasIndex(x => x.OrganizationId);
        b.HasIndex(x => new { x.Status, x.RegionId });
        b.HasOne(x => x.Organization).WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Region).WithMany().HasForeignKey(x => x.RegionId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne(x => x.Township).WithMany().HasForeignKey(x => x.TownshipId).OnDelete(DeleteBehavior.SetNull);
    }

    public void Configure(EntityTypeBuilder<NightlifeListing> b)
    {
        b.ToTable("nightlife_listings");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.OrganizationId).HasColumnName("organization_id");
        b.Property(x => x.RegionId).HasColumnName("region_id");
        b.Property(x => x.TownshipId).HasColumnName("township_id");
        b.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.IsFeatured).HasColumnName("is_featured");
        b.Property(x => x.FeaturedOrder).HasColumnName("featured_order");
        b.Property(x => x.NameEn).HasColumnName("name_en").HasMaxLength(250).IsRequired();
        b.Property(x => x.NameMy).HasColumnName("name_my").HasMaxLength(250).IsRequired();
        b.Property(x => x.DescriptionEn).HasColumnName("description_en");
        b.Property(x => x.DescriptionMy).HasColumnName("description_my");
        b.Property(x => x.VenueType).HasColumnName("venue_type").HasMaxLength(64);
        b.Property(x => x.Highlights).HasColumnName("highlights").HasColumnType("text[]");
        b.Property(x => x.MinAge).HasColumnName("min_age");
        b.Property(x => x.DressCode).HasColumnName("dress_code").HasMaxLength(120);
        b.Property(x => x.OpeningHoursJson).HasColumnName("opening_hours_json").HasColumnType("jsonb");
        b.Property(x => x.EntryFee).HasColumnName("entry_fee").HasPrecision(18, 2);
        b.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(3).IsRequired();
        b.Property(x => x.AddressEn).HasColumnName("address_en").HasMaxLength(500);
        b.Property(x => x.AddressMy).HasColumnName("address_my").HasMaxLength(500);
        b.Property(x => x.Latitude).HasColumnName("latitude").HasPrecision(9, 6);
        b.Property(x => x.Longitude).HasColumnName("longitude").HasPrecision(9, 6);
        b.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(50);
        b.Property(x => x.Email).HasColumnName("email").HasMaxLength(254);
        b.Property(x => x.Website).HasColumnName("website").HasMaxLength(500);
        b.Property(x => x.CoverMediaId).HasColumnName("cover_media_id");
        b.Property(x => x.GalleryMediaIds).HasColumnName("gallery_media_ids").HasColumnType("uuid[]");
        b.Property(x => x.ReviewNote).HasColumnName("review_note").HasMaxLength(1000);
        b.Property(x => x.SubmittedAt).HasColumnName("submitted_at");
        b.Property(x => x.PublishedAt).HasColumnName("published_at");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        b.HasIndex(x => x.OrganizationId);
        b.HasIndex(x => new { x.Status, x.RegionId });
        b.HasOne(x => x.Organization).WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Region).WithMany().HasForeignKey(x => x.RegionId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne(x => x.Township).WithMany().HasForeignKey(x => x.TownshipId).OnDelete(DeleteBehavior.SetNull);
    }

    public void Configure(EntityTypeBuilder<GroundTransportListing> b)
    {
        b.ToTable("ground_transport_listings");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.OrganizationId).HasColumnName("organization_id");
        b.Property(x => x.RegionId).HasColumnName("region_id");
        b.Property(x => x.TownshipId).HasColumnName("township_id");
        b.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.IsFeatured).HasColumnName("is_featured");
        b.Property(x => x.FeaturedOrder).HasColumnName("featured_order");
        b.Property(x => x.NameEn).HasColumnName("name_en").HasMaxLength(250).IsRequired();
        b.Property(x => x.NameMy).HasColumnName("name_my").HasMaxLength(250).IsRequired();
        b.Property(x => x.DescriptionEn).HasColumnName("description_en");
        b.Property(x => x.DescriptionMy).HasColumnName("description_my");
        b.Property(x => x.TransportTypes).HasColumnName("transport_types").HasColumnType("text[]");
        b.Property(x => x.WithDriverAvailable).HasColumnName("with_driver_available");
        b.Property(x => x.SelfDriveAvailable).HasColumnName("self_drive_available");
        b.Property(x => x.ServiceRegionIds).HasColumnName("service_region_ids").HasColumnType("uuid[]");
        b.Property(x => x.FleetRatesJson).HasColumnName("fleet_rates_json").HasColumnType("jsonb");
        b.Property(x => x.StartingDailyRate).HasColumnName("starting_daily_rate").HasPrecision(18, 2);
        b.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(3).IsRequired();
        b.Property(x => x.AddressEn).HasColumnName("address_en").HasMaxLength(500);
        b.Property(x => x.AddressMy).HasColumnName("address_my").HasMaxLength(500);
        b.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(50);
        b.Property(x => x.Email).HasColumnName("email").HasMaxLength(254);
        b.Property(x => x.Website).HasColumnName("website").HasMaxLength(500);
        b.Property(x => x.CoverMediaId).HasColumnName("cover_media_id");
        b.Property(x => x.GalleryMediaIds).HasColumnName("gallery_media_ids").HasColumnType("uuid[]");
        b.Property(x => x.ReviewNote).HasColumnName("review_note").HasMaxLength(1000);
        b.Property(x => x.SubmittedAt).HasColumnName("submitted_at");
        b.Property(x => x.PublishedAt).HasColumnName("published_at");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        b.HasIndex(x => x.OrganizationId);
        b.HasIndex(x => new { x.Status, x.RegionId });
        b.HasOne(x => x.Organization).WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Region).WithMany().HasForeignKey(x => x.RegionId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne(x => x.Township).WithMany().HasForeignKey(x => x.TownshipId).OnDelete(DeleteBehavior.SetNull);
    }

    public void Configure(EntityTypeBuilder<RetailListing> b)
    {
        b.ToTable("retail_listings");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.OrganizationId).HasColumnName("organization_id");
        b.Property(x => x.RegionId).HasColumnName("region_id");
        b.Property(x => x.TownshipId).HasColumnName("township_id");
        b.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.IsFeatured).HasColumnName("is_featured");
        b.Property(x => x.FeaturedOrder).HasColumnName("featured_order");
        b.Property(x => x.NameEn).HasColumnName("name_en").HasMaxLength(250).IsRequired();
        b.Property(x => x.NameMy).HasColumnName("name_my").HasMaxLength(250).IsRequired();
        b.Property(x => x.DescriptionEn).HasColumnName("description_en");
        b.Property(x => x.DescriptionMy).HasColumnName("description_my");
        b.Property(x => x.ProductCategories).HasColumnName("product_categories").HasColumnType("text[]");
        b.Property(x => x.LocalArtisanVerified).HasColumnName("local_artisan_verified");
        b.Property(x => x.PaymentMethods).HasColumnName("payment_methods").HasColumnType("text[]");
        b.Property(x => x.InternationalShipping).HasColumnName("international_shipping");
        b.Property(x => x.OpeningHoursJson).HasColumnName("opening_hours_json").HasColumnType("jsonb");
        b.Property(x => x.AddressEn).HasColumnName("address_en").HasMaxLength(500);
        b.Property(x => x.AddressMy).HasColumnName("address_my").HasMaxLength(500);
        b.Property(x => x.Latitude).HasColumnName("latitude").HasPrecision(9, 6);
        b.Property(x => x.Longitude).HasColumnName("longitude").HasPrecision(9, 6);
        b.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(50);
        b.Property(x => x.Email).HasColumnName("email").HasMaxLength(254);
        b.Property(x => x.Website).HasColumnName("website").HasMaxLength(500);
        b.Property(x => x.CoverMediaId).HasColumnName("cover_media_id");
        b.Property(x => x.GalleryMediaIds).HasColumnName("gallery_media_ids").HasColumnType("uuid[]");
        b.Property(x => x.ReviewNote).HasColumnName("review_note").HasMaxLength(1000);
        b.Property(x => x.SubmittedAt).HasColumnName("submitted_at");
        b.Property(x => x.PublishedAt).HasColumnName("published_at");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        b.HasIndex(x => x.OrganizationId);
        b.HasIndex(x => new { x.Status, x.RegionId });
        b.HasOne(x => x.Organization).WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Region).WithMany().HasForeignKey(x => x.RegionId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne(x => x.Township).WithMany().HasForeignKey(x => x.TownshipId).OnDelete(DeleteBehavior.SetNull);
    }

    public void Configure(EntityTypeBuilder<EventOrganizerListing> b)
    {
        b.ToTable("event_organizer_listings");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.OrganizationId).HasColumnName("organization_id");
        b.Property(x => x.RegionId).HasColumnName("region_id");
        b.Property(x => x.TownshipId).HasColumnName("township_id");
        b.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.IsFeatured).HasColumnName("is_featured");
        b.Property(x => x.FeaturedOrder).HasColumnName("featured_order");
        b.Property(x => x.NameEn).HasColumnName("name_en").HasMaxLength(250).IsRequired();
        b.Property(x => x.NameMy).HasColumnName("name_my").HasMaxLength(250).IsRequired();
        b.Property(x => x.DescriptionEn).HasColumnName("description_en");
        b.Property(x => x.DescriptionMy).HasColumnName("description_my");
        b.Property(x => x.EventTypes).HasColumnName("event_types").HasColumnType("text[]");
        b.Property(x => x.MaxAttendeeCapacity).HasColumnName("max_attendee_capacity");
        b.Property(x => x.ServiceRegionIds).HasColumnName("service_region_ids").HasColumnType("uuid[]");
        b.Property(x => x.PackagesJson).HasColumnName("packages_json").HasColumnType("jsonb");
        b.Property(x => x.AddressEn).HasColumnName("address_en").HasMaxLength(500);
        b.Property(x => x.AddressMy).HasColumnName("address_my").HasMaxLength(500);
        b.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(50);
        b.Property(x => x.Email).HasColumnName("email").HasMaxLength(254);
        b.Property(x => x.Website).HasColumnName("website").HasMaxLength(500);
        b.Property(x => x.CoverMediaId).HasColumnName("cover_media_id");
        b.Property(x => x.GalleryMediaIds).HasColumnName("gallery_media_ids").HasColumnType("uuid[]");
        b.Property(x => x.ReviewNote).HasColumnName("review_note").HasMaxLength(1000);
        b.Property(x => x.SubmittedAt).HasColumnName("submitted_at");
        b.Property(x => x.PublishedAt).HasColumnName("published_at");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        b.HasIndex(x => x.OrganizationId);
        b.HasIndex(x => new { x.Status, x.RegionId });
        b.HasOne(x => x.Organization).WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Region).WithMany().HasForeignKey(x => x.RegionId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne(x => x.Township).WithMany().HasForeignKey(x => x.TownshipId).OnDelete(DeleteBehavior.SetNull);
    }

    public void Configure(EntityTypeBuilder<RegionalTip> b)
    {
        b.ToTable("regional_tips");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.RegionId).HasColumnName("region_id");
        b.Property(x => x.AuthorUserId).HasColumnName("author_user_id");
        b.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.TipType).HasColumnName("tip_type").HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.TitleEn).HasColumnName("title_en").HasMaxLength(250).IsRequired();
        b.Property(x => x.TitleMy).HasColumnName("title_my").HasMaxLength(250).IsRequired();
        b.Property(x => x.ContentEn).HasColumnName("content_en").IsRequired();
        b.Property(x => x.ContentMy).HasColumnName("content_my").IsRequired();
        b.Property(x => x.CoverMediaId).HasColumnName("cover_media_id");
        b.Property(x => x.GalleryMediaIds).HasColumnName("gallery_media_ids").HasColumnType("uuid[]");
        b.Property(x => x.PublishedAt).HasColumnName("published_at");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        b.HasIndex(x => new { x.Status, x.RegionId, x.TipType });
        b.HasOne(x => x.Region).WithMany().HasForeignKey(x => x.RegionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.AuthorUser).WithMany().HasForeignKey(x => x.AuthorUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
