using System.Text.Json;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Dtos.Organizations;

namespace Idtp.Service.Dtos;

public static class OrganizationMappings
{
    public static OrganizationDto ToDto(this Organization org)
    {
        ArgumentNullException.ThrowIfNull(org);

        var socialLinks = DeserializeOrDefault<Dictionary<string, string>>(org.SocialLinksJson);
        var credentials = DeserializeOrDefault<List<OrganizationCredentialItemDto>>(org.CredentialsJson) ?? [];

        return new OrganizationDto(
            Id: org.Id,
            Category: org.Category.ToString(),
            Status: org.Status.ToString(),
            LegalNameEn: org.LegalNameEn,
            LegalNameMy: org.LegalNameMy,
            DisplayNameEn: org.DisplayNameEn,
            DisplayNameMy: org.DisplayNameMy,
            YearEstablished: org.YearEstablished,
            RegionId: org.RegionId,
            TownshipId: org.TownshipId,
            AddressEn: org.AddressEn,
            AddressMy: org.AddressMy,
            Phone: org.Phone,
            Email: org.Email,
            Website: org.Website,
            SocialLinks: socialLinks,
            LogoMediaId: org.LogoMediaId,
            LicenseNumber: org.LicenseNumber,
            Credentials: credentials,
            ManualBookingEnabled: org.ManualBookingEnabled,
            ApprovedAt: org.ApprovedAt,
            Version: org.Version,
            CreatedAt: org.CreatedAt,
            UpdatedAt: org.UpdatedAt);
    }

    public static OrganizationMemberDto ToDto(this OrganizationMember member)
    {
        ArgumentNullException.ThrowIfNull(member);

        var effectivePerms = member.Role == OrganizationMemberRole.Owner
            ? OrganizationPermissions.All
            : member.Permissions;

        return new OrganizationMemberDto(
            Id: member.Id,
            OrganizationId: member.OrganizationId,
            UserId: member.UserId,
            Email: member.User?.Email ?? member.InvitedEmail,
            DisplayName: member.User?.DisplayName,
            Role: member.Role.ToString(),
            Permissions: effectivePerms,
            Status: member.Status.ToString(),
            CreatedAt: member.CreatedAt);
    }

    public static string? SerializeJson<T>(T? value) =>
        value is null ? null : JsonSerializer.Serialize(value);

    private static T? DeserializeOrDefault<T>(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return default;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(json);
        }
        catch (JsonException)
        {
            return default;
        }
    }
}
