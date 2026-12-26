using Idtp.Entity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Idtp.DBAccess.Configurations;

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("audit_logs");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("id");
        builder.Property(a => a.ActorUserId).HasColumnName("actor_user_id");
        builder.Property(a => a.ActorEmail).HasColumnName("actor_email").HasMaxLength(254);

        builder.Property(a => a.Action).HasColumnName("action").HasMaxLength(120).IsRequired();
        builder.Property(a => a.EntityType).HasColumnName("entity_type").HasMaxLength(80).IsRequired();
        builder.Property(a => a.EntityId).HasColumnName("entity_id").HasMaxLength(80).IsRequired();
        builder.Property(a => a.Outcome).HasColumnName("outcome").HasMaxLength(32).IsRequired();

        builder.Property(a => a.DetailsJson).HasColumnName("details_json").HasColumnType("jsonb");
        builder.Property(a => a.IpAddress).HasColumnName("ip_address").HasMaxLength(64);
        builder.Property(a => a.TraceId).HasColumnName("trace_id").HasMaxLength(64);
        builder.Property(a => a.CreatedAt).HasColumnName("created_at");

        builder.HasIndex(a => a.CreatedAt);
        builder.HasIndex(a => new { a.ActorUserId, a.CreatedAt });
        builder.HasIndex(a => new { a.Action, a.CreatedAt });
        builder.HasIndex(a => new { a.EntityType, a.EntityId });
    }
}
