using Idtp.Entity.Common;
using Idtp.Entity.Enums;

namespace Idtp.Entity.Entities;

public sealed class Organization : IAuditableEntity, IVersionedEntity
{
    public Guid Id { get; set; }
    public uint Version { get; set; }
    public StakeholderCategory Category { get; set; }
    public OrganizationStatus Status { get; set; } = OrganizationStatus.PendingVerification;

    public required string LegalNameEn { get; set; }
    public required string LegalNameMy { get; set; }
    public string? DisplayNameEn { get; set; }
    public string? DisplayNameMy { get; set; }
    public short? YearEstablished { get; set; }

    public Guid? RegionId { get; set; }
    public Region? Region { get; set; }
    public Guid? TownshipId { get; set; }
    public Region? Township { get; set; }

    public string? AddressEn { get; set; }
    public string? AddressMy { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }
    public string? SocialLinksJson { get; set; }
    public Guid? LogoMediaId { get; set; }

    public string? LicenseNumber { get; set; }
    public string? CredentialsJson { get; set; }
    public bool ManualBookingEnabled { get; set; } = true;
    public string? BookingPolicyJson { get; set; }

    public Guid? CreatedByUserId { get; set; }
    public Guid? ApprovedByUserId { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    public ICollection<OrganizationMember> Members { get; set; } = new List<OrganizationMember>();

    public string GetDisplayName(string locale) =>
        string.Equals(locale, "my", StringComparison.OrdinalIgnoreCase)
            ? (string.IsNullOrWhiteSpace(DisplayNameMy) ? LegalNameMy : DisplayNameMy)
            : (string.IsNullOrWhiteSpace(DisplayNameEn) ? LegalNameEn : DisplayNameEn);
}
