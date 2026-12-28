using Idtp.Entity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Idtp.DBAccess.Configurations;

internal sealed class CatalogOptionConfiguration : IEntityTypeConfiguration<CatalogOption>
{
    public void Configure(EntityTypeBuilder<CatalogOption> builder)
    {
        builder.ToTable("catalog_options");

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).HasColumnName("id");
        builder.Property(o => o.Group).HasColumnName("option_group").HasMaxLength(64).IsRequired();
        builder.Property(o => o.SubGroup).HasColumnName("sub_group").HasMaxLength(64);
        builder.Property(o => o.Code).HasColumnName("code").HasMaxLength(100).IsRequired();
        builder.Property(o => o.NameEn).HasColumnName("name_en").HasMaxLength(200).IsRequired();
        builder.Property(o => o.NameMy).HasColumnName("name_my").HasMaxLength(200).IsRequired();
        builder.Property(o => o.OrganizationId).HasColumnName("organization_id");
        builder.Property(o => o.SortOrder).HasColumnName("sort_order");
        builder.Property(o => o.IsActive).HasColumnName("is_active");
        builder.Property(o => o.CreatedAt).HasColumnName("created_at");
        builder.Property(o => o.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(o => new { o.Group, o.OrganizationId, o.IsActive, o.SortOrder });
        builder.HasIndex(o => new { o.Group, o.Code })
            .IsUnique()
            .HasFilter("organization_id IS NULL");
        builder.HasIndex(o => new { o.Group, o.Code, o.OrganizationId })
            .IsUnique()
            .HasFilter("organization_id IS NOT NULL");

        builder.HasOne(o => o.Organization)
            .WithMany()
            .HasForeignKey(o => o.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
