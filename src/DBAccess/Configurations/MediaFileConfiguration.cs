using Idtp.Entity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Idtp.DBAccess.Configurations;

internal sealed class MediaFileConfiguration : IEntityTypeConfiguration<MediaFile>
{
    public void Configure(EntityTypeBuilder<MediaFile> builder)
    {
        builder.ToTable("media_files");

        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).HasColumnName("id");
        builder.Property(m => m.OrganizationId).HasColumnName("organization_id");
        builder.Property(m => m.UploadedByUserId).HasColumnName("uploaded_by_user_id");

        builder.Property(m => m.Category)
            .HasColumnName("category")
            .HasConversion<string>()
            .HasMaxLength(24);

        builder.Property(m => m.IsExternalLink).HasColumnName("is_external_link");
        builder.Property(m => m.StoragePathOrUrl).HasColumnName("storage_path_or_url").HasMaxLength(2048).IsRequired();
        builder.Property(m => m.OriginalFileName).HasColumnName("original_file_name").HasMaxLength(255);
        builder.Property(m => m.ContentType).HasColumnName("content_type").HasMaxLength(128).IsRequired();
        builder.Property(m => m.SizeBytes).HasColumnName("size_bytes");
        builder.Property(m => m.Sha256Hash).HasColumnName("sha256_hash").HasMaxLength(64);
        builder.Property(m => m.AltTextEn).HasColumnName("alt_text_en").HasMaxLength(500);
        builder.Property(m => m.AltTextMy).HasColumnName("alt_text_my").HasMaxLength(500);
        builder.Property(m => m.CreatedAt).HasColumnName("created_at");
        builder.Property(m => m.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(m => m.OrganizationId);

        builder.HasOne(m => m.Organization)
            .WithMany()
            .HasForeignKey(m => m.OrganizationId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(m => m.UploadedByUser)
            .WithMany()
            .HasForeignKey(m => m.UploadedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
