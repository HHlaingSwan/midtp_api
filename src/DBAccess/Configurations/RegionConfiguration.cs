using Idtp.Entity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Idtp.DBAccess.Configurations;

internal sealed class RegionConfiguration : IEntityTypeConfiguration<Region>
{
    public void Configure(EntityTypeBuilder<Region> builder)
    {
        builder.ToTable("regions");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("id");
        builder.Property(r => r.Code).HasColumnName("code").HasMaxLength(64).IsRequired();

        builder.Property(r => r.Level)
            .HasColumnName("level")
            .HasConversion<string>()
            .HasMaxLength(24);

        builder.Property(r => r.ParentId).HasColumnName("parent_id");
        builder.Property(r => r.CountryId).HasColumnName("country_id");
        builder.Property(r => r.NameEn).HasColumnName("name_en").HasMaxLength(200).IsRequired();
        builder.Property(r => r.NameMy).HasColumnName("name_my").HasMaxLength(200).IsRequired();
        builder.Property(r => r.IsActive).HasColumnName("is_active");
        builder.Property(r => r.SortOrder).HasColumnName("sort_order");
        builder.Property(r => r.CreatedAt).HasColumnName("created_at");
        builder.Property(r => r.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(r => r.Code).IsUnique();
        builder.HasIndex(r => new { r.Level, r.IsActive, r.SortOrder });
        builder.HasIndex(r => r.ParentId);
        builder.HasIndex(r => r.CountryId);

        builder.HasOne(r => r.Parent)
            .WithMany(r => r.Children)
            .HasForeignKey(r => r.ParentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Country)
            .WithMany()
            .HasForeignKey(r => r.CountryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
