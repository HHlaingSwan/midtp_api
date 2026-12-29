using Idtp.Service.Interfaces.Services;
using Idtp.Service.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Idtp.Service;

public static class DependencyInjection
{
    public static IServiceCollection AddServices(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IMeService, MeService>();
        services.AddScoped<IAdminUserService, AdminUserService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IGeographyService, GeographyService>();
        services.AddScoped<IAdminGeographyService, AdminGeographyService>();
        services.AddScoped<IOrganizationAccessGuard, OrganizationAccessGuard>();
        services.AddScoped<IProviderOrganizationService, ProviderOrganizationService>();
        services.AddScoped<IAdminOrganizationService, AdminOrganizationService>();
        services.AddScoped<IAdminHotelImportService, AdminHotelImportService>();
        services.AddScoped<IMediaService, MediaService>();
        services.AddScoped<ICatalogOptionService, CatalogOptionService>();
        services.AddScoped<IProviderHotelService, ProviderHotelService>();
        services.AddScoped<IProviderTourService, ProviderTourService>();
        services.AddScoped<IProviderGuideService, ProviderGuideService>();
        services.AddScoped<IProviderDiningService, ProviderDiningService>();
        services.AddScoped<IProviderWellnessService, ProviderWellnessService>();
        services.AddScoped<IProviderNightlifeService, ProviderNightlifeService>();
        services.AddScoped<IProviderGroundTransportService, ProviderGroundTransportService>();
        services.AddScoped<IProviderRetailService, ProviderRetailService>();
        services.AddScoped<IProviderEventOrganizerService, ProviderEventOrganizerService>();
        services.AddScoped<IAdminCatalogService, AdminCatalogService>();
        services.AddScoped<IPublicCatalogService, PublicCatalogService>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<IEnquiryService, EnquiryService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IAdminReportService, AdminReportService>();
        services.AddScoped<IProviderReportService, ProviderReportService>();

        return services;
    }
}
