using Idtp.Entity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Idtp.DBAccess.Configurations;

internal sealed class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
    {
        builder.ToTable("idempotency_keys");

        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).HasColumnName("id");
        builder.Property(i => i.ScopeKey).HasColumnName("scope_key").HasMaxLength(128).IsRequired();
        builder.Property(i => i.KeyHash).HasColumnName("key_hash").HasMaxLength(128).IsRequired();
        builder.Property(i => i.Route).HasColumnName("route").HasMaxLength(256).IsRequired();
        builder.Property(i => i.RequestHash).HasColumnName("request_hash").HasMaxLength(128).IsRequired();

        builder.Property(i => i.IsCompleted).HasColumnName("is_completed");
        builder.Property(i => i.StatusCode).HasColumnName("status_code");
        builder.Property(i => i.ResponseContentType).HasColumnName("response_content_type").HasMaxLength(128);
        builder.Property(i => i.ResponseBody).HasColumnName("response_body");

        builder.Property(i => i.CreatedAt).HasColumnName("created_at");
        builder.Property(i => i.ExpiresAt).HasColumnName("expires_at");

        builder.HasIndex(i => new { i.ScopeKey, i.KeyHash }).IsUnique();
        builder.HasIndex(i => i.ExpiresAt);
    }
}
