namespace Idtp.Service.Dtos.Organizations;

public sealed record OrganizationCredentialItemDto(
    string Type,
    string ReferenceNumber,
    string? IssuingAuthority,
    DateOnly? IssuedOn,
    DateOnly? ExpiresOn,
    Guid? DocumentMediaId,
    string Status);

public sealed record OrganizationDto(
    Guid Id,
    string Category,
    string Status,
    string LegalNameEn,
    string LegalNameMy,
    string? DisplayNameEn,
    string? DisplayNameMy,
    short? YearEstablished,
    Guid? RegionId,
    Guid? TownshipId,
    string? AddressEn,
    string? AddressMy,
    string? Phone,
    string? Email,
    string? Website,
    IReadOnlyDictionary<string, string>? SocialLinks,
    Guid? LogoMediaId,
    string? LicenseNumber,
    IReadOnlyList<OrganizationCredentialItemDto> Credentials,
    bool ManualBookingEnabled,
    DateTimeOffset? ApprovedAt,
    uint Version,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);

public sealed record OrganizationMemberDto(
    Guid Id,
    Guid OrganizationId,
    Guid? UserId,
    string? Email,
    string? DisplayName,
    string Role,
    IReadOnlyList<string> Permissions,
    string Status,
    DateTimeOffset CreatedAt);

public sealed record PendingInvitationDto(
    Guid InvitationId,
    Guid OrganizationId,
    string OrganizationNameEn,
    string OrganizationNameMy,
    string Category,
    string Role,
    IReadOnlyList<string> Permissions,
    DateTimeOffset ExpiresAt);

public sealed record InviteMemberResponse(
    OrganizationMemberDto Member,
    string InvitationToken);

public sealed record UpdateProviderOrganizationRequest(
    string? DisplayNameEn,
    string? DisplayNameMy,
    short? YearEstablished,
    Guid? RegionId,
    Guid? TownshipId,
    string? AddressEn,
    string? AddressMy,
    string? Phone,
    string? Email,
    string? Website,
    Dictionary<string, string>? SocialLinks,
    Guid? LogoMediaId,
    string? LicenseNumber,
    bool? ManualBookingEnabled,
    uint? ExpectedVersion = null);

public sealed record UpdateOrganizationCredentialsRequest(
    string? LicenseNumber,
    IReadOnlyList<OrganizationCredentialItemDto> Credentials,
    uint? ExpectedVersion = null);

public sealed record InviteOrganizationMemberRequest(
    string Email,
    string Role,
    IReadOnlyList<string>? Permissions = null);

public sealed record UpdateOrganizationMemberRequest(
    string? Role,
    IReadOnlyList<string>? Permissions,
    string? Status);

public sealed record CreateAdminOrganizationRequest(
    string Category,
    string LegalNameEn,
    string LegalNameMy,
    string? DisplayNameEn = null,
    string? DisplayNameMy = null,
    short? YearEstablished = null,
    Guid? RegionId = null,
    Guid? TownshipId = null,
    string? AddressEn = null,
    string? AddressMy = null,
    string? Phone = null,
    string? Email = null,
    string? Website = null,
    string? LicenseNumber = null,
    string? OwnerEmail = null,
    string? OwnerPassword = null,
    string? OwnerDisplayName = null,
    bool VerifyImmediately = false);

public sealed record UpdateAdminOrganizationRequest(
    string LegalNameEn,
    string LegalNameMy,
    string? DisplayNameEn,
    string? DisplayNameMy,
    short? YearEstablished,
    Guid? RegionId,
    Guid? TownshipId,
    string? AddressEn,
    string? AddressMy,
    string? Phone,
    string? Email,
    string? Website,
    string? LicenseNumber,
    bool ManualBookingEnabled,
    uint? ExpectedVersion = null);

public sealed record UpdateOrganizationStatusRequest(string Status, uint? ExpectedVersion = null);

public sealed record ChangeOrganizationCategoryRequest(string Category, uint? ExpectedVersion = null);
