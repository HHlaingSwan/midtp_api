using Idtp.Entity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Idtp.DBAccess.Configurations;

internal sealed class EmailOutboxMessageConfiguration : IEntityTypeConfiguration<EmailOutboxMessage>
{
    public void Configure(EntityTypeBuilder<EmailOutboxMessage> builder)
    {
        builder.ToTable("email_outbox");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id");
        builder.Property(e => e.ToEmail).HasColumnName("to_email").HasMaxLength(320).IsRequired();
        builder.Property(e => e.Subject).HasColumnName("subject").HasMaxLength(300).IsRequired();
        builder.Property(e => e.Body).HasColumnName("body").IsRequired();

        builder.Property(e => e.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(24)
            .IsRequired();

        builder.Property(e => e.Attempts).HasColumnName("attempts");
        builder.Property(e => e.NextAttemptAt).HasColumnName("next_attempt_at");
        builder.Property(e => e.LeasedUntil).HasColumnName("leased_until");
        builder.Property(e => e.LeaseToken).HasColumnName("lease_token");
        builder.Property(e => e.LastError).HasColumnName("last_error").HasMaxLength(500);

        builder.Property(e => e.CreatedAt).HasColumnName("created_at");
        builder.Property(e => e.SentAt).HasColumnName("sent_at");

        builder.HasIndex(e => new { e.Status, e.NextAttemptAt });
        builder.HasIndex(e => e.SentAt);
    }
}
