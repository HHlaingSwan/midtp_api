using Idtp.Entity.Entities;
using Idtp.Service.Dtos.Geography;

namespace Idtp.Service.Dtos;

public static class GeographyMappings
{
    public static RegionNodeDto ToNodeDto(this Region region, string locale)
    {
        ArgumentNullException.ThrowIfNull(region);

        return new RegionNodeDto(
            Id: region.Id,
            Code: region.Code,
            Level: region.Level.ToString(),
            ParentId: region.ParentId,
            CountryId: region.CountryId,
            Name: region.GetLocalizedName(locale),
            NameEn: region.NameEn,
            NameMy: region.NameMy,
            SortOrder: region.SortOrder);
    }

    public static AdminRegionDto ToAdminDto(this Region region)
    {
        ArgumentNullException.ThrowIfNull(region);

        return new AdminRegionDto(
            Id: region.Id,
            Code: region.Code,
            Level: region.Level.ToString(),
            ParentId: region.ParentId,
            CountryId: region.CountryId,
            NameEn: region.NameEn,
            NameMy: region.NameMy,
            IsActive: region.IsActive,
            SortOrder: region.SortOrder,
            Version: region.Version,
            CreatedAt: region.CreatedAt,
            UpdatedAt: region.UpdatedAt);
    }

    public static NationalityDto ToDto(this Nationality nationality, string locale)
    {
        ArgumentNullException.ThrowIfNull(nationality);

        return new NationalityDto(
            CountryCode: nationality.CountryCode,
            Name: nationality.GetLocalizedName(locale),
            NameEn: nationality.NameEn,
            NameMy: nationality.NameMy);
    }
}
