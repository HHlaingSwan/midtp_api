using Idtp.Entity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Idtp.DBAccess.Configurations;

internal sealed class BookingAndInboxConfigurations :
    IEntityTypeConfiguration<Booking>,
    IEntityTypeConfiguration<Enquiry>,
    IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Booking> b)
    {
        b.ToTable("bookings");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.BookingCode).HasColumnName("booking_code").HasMaxLength(32).IsRequired();
        b.Property(x => x.TravelerUserId).HasColumnName("traveler_user_id");
        b.Property(x => x.OrganizationId).HasColumnName("organization_id");
        b.Property(x => x.RegionId).HasColumnName("region_id");

        b.Property(x => x.ServiceKind).HasColumnName("service_kind").HasConversion<string>().HasMaxLength(24);
        b.Property(x => x.TargetId).HasColumnName("target_id");
        b.Property(x => x.RoomTypeId).HasColumnName("room_type_id");
        b.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32);

        b.Property(x => x.StartDate).HasColumnName("start_date");
        b.Property(x => x.EndDate).HasColumnName("end_date");
        b.Property(x => x.Adults).HasColumnName("adults");
        b.Property(x => x.Children).HasColumnName("children");
        b.Property(x => x.UnitsOrPax).HasColumnName("units_or_pax");

        b.Property(x => x.UnitPrice).HasColumnName("unit_price").HasPrecision(18, 2);
        b.Property(x => x.TotalAmount).HasColumnName("total_amount").HasPrecision(18, 2);
        b.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(3).IsRequired();
        b.Property(x => x.TermsSnapshotJson).HasColumnName("terms_snapshot_json").HasColumnType("jsonb").IsRequired();

        b.Property(x => x.TravelerEmail).HasColumnName("traveler_email").HasMaxLength(254).IsRequired();
        b.Property(x => x.TravelerPhone).HasColumnName("traveler_phone").HasMaxLength(50);
        b.Property(x => x.TravelerNote).HasColumnName("traveler_note").HasMaxLength(1000);

        b.Property(x => x.ClaimedByUserId).HasColumnName("claimed_by_user_id");
        b.Property(x => x.ClaimedAt).HasColumnName("claimed_at");
        b.Property(x => x.DecidedByUserId).HasColumnName("decided_by_user_id");
        b.Property(x => x.DecidedAt).HasColumnName("decided_at");
        b.Property(x => x.DecisionReason).HasColumnName("decision_reason").HasMaxLength(1000);
        b.Property(x => x.PrivateOperatorNote).HasColumnName("private_operator_note").HasMaxLength(1000);

        b.Property(x => x.ExpiresAt).HasColumnName("expires_at");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at");

        b.HasIndex(x => x.BookingCode).IsUnique();
        b.HasIndex(x => new { x.TravelerUserId, x.CreatedAt });
        b.HasIndex(x => new { x.OrganizationId, x.Status, x.CreatedAt });
        b.HasIndex(x => new { x.Status, x.ExpiresAt });
        b.HasIndex(x => new { x.TargetId, x.RoomTypeId, x.Status, x.StartDate, x.EndDate });

        b.HasOne(x => x.TravelerUser).WithMany().HasForeignKey(x => x.TravelerUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Organization).WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Region).WithMany().HasForeignKey(x => x.RegionId).OnDelete(DeleteBehavior.SetNull);
    }

    public void Configure(EntityTypeBuilder<Enquiry> b)
    {
        b.ToTable("enquiries");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.TravelerUserId).HasColumnName("traveler_user_id");
        b.Property(x => x.OrganizationId).HasColumnName("organization_id");
        b.Property(x => x.Category).HasColumnName("category").HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.TargetId).HasColumnName("target_id");
        b.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(24);
        b.Property(x => x.Subject).HasColumnName("subject").HasMaxLength(250).IsRequired();
        b.Property(x => x.Message).HasColumnName("message").HasMaxLength(2000).IsRequired();
        b.Property(x => x.ContactEmail).HasColumnName("contact_email").HasMaxLength(254);
        b.Property(x => x.ContactPhone).HasColumnName("contact_phone").HasMaxLength(50).IsRequired();
        b.Property(x => x.ReplyMessage).HasColumnName("reply_message").HasMaxLength(2000);
        b.Property(x => x.PrivateOperatorNote).HasColumnName("private_operator_note").HasMaxLength(1000);
        b.Property(x => x.RepliedByUserId).HasColumnName("replied_by_user_id");
        b.Property(x => x.RepliedAt).HasColumnName("replied_at");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at");

        b.HasIndex(x => new { x.TravelerUserId, x.CreatedAt });
        b.HasIndex(x => new { x.OrganizationId, x.Status, x.CreatedAt });

        b.HasOne(x => x.TravelerUser).WithMany().HasForeignKey(x => x.TravelerUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Organization).WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<Notification> b)
    {
        b.ToTable("notifications");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.RecipientUserId).HasColumnName("recipient_user_id");
        b.Property(x => x.OrganizationId).HasColumnName("organization_id");
        b.Property(x => x.Type).HasColumnName("type").HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.TitleEn).HasColumnName("title_en").HasMaxLength(250).IsRequired();
        b.Property(x => x.TitleMy).HasColumnName("title_my").HasMaxLength(250).IsRequired();
        b.Property(x => x.BodyEn).HasColumnName("body_en").HasMaxLength(1000).IsRequired();
        b.Property(x => x.BodyMy).HasColumnName("body_my").HasMaxLength(1000).IsRequired();
        b.Property(x => x.ReferenceType).HasColumnName("reference_type").HasMaxLength(32);
        b.Property(x => x.ReferenceId).HasColumnName("reference_id");
        b.Property(x => x.IsRead).HasColumnName("is_read");
        b.Property(x => x.ReadAt).HasColumnName("read_at");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");

        b.HasIndex(x => new { x.RecipientUserId, x.IsRead, x.CreatedAt });

        b.HasOne(x => x.RecipientUser).WithMany().HasForeignKey(x => x.RecipientUserId).OnDelete(DeleteBehavior.Cascade);
    }
}
