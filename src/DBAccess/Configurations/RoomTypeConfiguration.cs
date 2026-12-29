using Idtp.Entity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Idtp.DBAccess.Configurations;

internal sealed class RoomTypeConfiguration : IEntityTypeConfiguration<RoomType>
{
    public void Configure(EntityTypeBuilder<RoomType> builder)
    {
        builder.ToTable("room_types");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("id");
        builder.Property(r => r.PropertyId).HasColumnName("property_id");
        builder.Property(r => r.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32);
        builder.Property(r => r.RoomCategory).HasColumnName("room_category").HasMaxLength(120);

        builder.Property(r => r.NameEn).HasColumnName("name_en").HasMaxLength(200).IsRequired();
        builder.Property(r => r.NameMy).HasColumnName("name_my").HasMaxLength(200).IsRequired();
        builder.Property(r => r.DescriptionEn).HasColumnName("description_en");
        builder.Property(r => r.DescriptionMy).HasColumnName("description_my");

        builder.Property(r => r.MaxGuests).HasColumnName("max_guests");
        builder.Property(r => r.MaxAdults).HasColumnName("max_adults");
        builder.Property(r => r.MaxChildren).HasColumnName("max_children");
        builder.Property(r => r.TotalRooms).HasColumnName("total_rooms");

        builder.Property(r => r.BasePrice).HasColumnName("base_price").HasPrecision(18, 2);
        builder.Property(r => r.Currency).HasColumnName("currency").HasMaxLength(3).IsRequired();
        builder.Property(r => r.BreakfastIncluded).HasColumnName("breakfast_included");

        builder.Property(r => r.BedsJson).HasColumnName("beds_json").HasColumnType("jsonb");
        builder.Property(r => r.Amenities).HasColumnName("amenities").HasColumnType("text[]");
        builder.Property(r => r.GalleryMediaIds).HasColumnName("gallery_media_ids").HasColumnType("uuid[]");

        builder.Property(r => r.CreatedAt).HasColumnName("created_at");
        builder.Property(r => r.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(r => r.PropertyId);
        builder.HasIndex(r => r.GalleryMediaIds).HasMethod("gin");

        builder.HasOne(r => r.Property)
            .WithMany(p => p.RoomTypes)
            .HasForeignKey(r => r.PropertyId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
