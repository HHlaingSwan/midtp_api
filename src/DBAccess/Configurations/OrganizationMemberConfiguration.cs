using Idtp.Entity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Idtp.DBAccess.Configurations;

internal sealed class OrganizationMemberConfiguration : IEntityTypeConfiguration<OrganizationMember>
{
    public void Configure(EntityTypeBuilder<OrganizationMember> builder)
    {
        builder.ToTable("organization_members");

        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).HasColumnName("id");
        builder.Property(m => m.OrganizationId).HasColumnName("organization_id");
        builder.Property(m => m.UserId).HasColumnName("user_id");
        builder.Property(m => m.InvitedEmail).HasColumnName("invited_email").HasMaxLength(254);

        builder.Property(m => m.Role)
            .HasColumnName("role")
            .HasConversion<string>()
            .HasMaxLength(24);

        builder.Property(m => m.Permissions)
            .HasColumnName("permissions")
            .HasColumnType("text[]");

        builder.Property(m => m.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(24);

        builder.Property(m => m.InviteTokenHash).HasColumnName("invite_token_hash").HasMaxLength(128);
        builder.Property(m => m.InviteExpiresAt).HasColumnName("invite_expires_at");
        builder.Property(m => m.CreatedAt).HasColumnName("created_at");
        builder.Property(m => m.UpdatedAt).HasColumnName("updated_at");

        builder.HasIndex(m => new { m.OrganizationId, m.UserId })
            .IsUnique()
            .HasFilter("user_id IS NOT NULL");

        builder.HasIndex(m => m.InviteTokenHash)
            .IsUnique()
            .HasFilter("invite_token_hash IS NOT NULL");

        builder.HasIndex(m => m.InvitedEmail);

        builder.HasOne(m => m.Organization)
            .WithMany(o => o.Members)
            .HasForeignKey(m => m.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(m => m.User)
            .WithMany()
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
