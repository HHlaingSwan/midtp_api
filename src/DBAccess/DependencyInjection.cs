using Idtp.DBAccess.Caching;
using Idtp.DBAccess.Context;
using Idtp.DBAccess.Email;
using Idtp.DBAccess.Repositories;
using Idtp.DBAccess.Security;
using Idtp.DBAccess.Seeding;
using Idtp.DBAccess.Storage;
using Idtp.DBAccess.Time;
using Idtp.DBAccess.Workers;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Idtp.DBAccess;

public static class DependencyInjection
{
    public static IServiceCollection AddDBAccess(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString("DefaultConnection");
        var redisConnection = configuration.GetConnectionString("Redis");

        services.Configure<GoogleAuthOptions>(configuration.GetSection(GoogleAuthOptions.SectionName));
        services.Configure<BootstrapAdminOptions>(configuration.GetSection(BootstrapAdminOptions.SectionName));
        services.Configure<MediaStorageOptions>(configuration.GetSection(MediaStorageOptions.SectionName));
        services.Configure<SmtpSettings>(configuration.GetSection(SmtpSettings.SectionName));

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IMediaStorage, LocalDiskMediaStorage>();
        services.AddSingleton<SmtpClientTransport>();
        services.AddScoped<IEmailSender, OutboxEmailSender>();
        services.AddMemoryCache();

        if (!string.IsNullOrWhiteSpace(redisConnection))
        {
            var safeConfig = redisConnection.Contains("abortConnect=", StringComparison.OrdinalIgnoreCase)
                ? redisConnection
                : $"{redisConnection},abortConnect=false,connectTimeout=2000,syncTimeout=1500";
            services.AddStackExchangeRedisCache(options => options.Configuration = safeConfig);
        }
        else
        {
            services.AddDistributedMemoryCache();
        }

        services.AddSingleton<ICacheService, RedisCacheService>();

        services.AddHttpClient<IGoogleTokenVerifier, GoogleTokenVerifier>(client =>
            client.Timeout = TimeSpan.FromSeconds(10));

        services.AddDbContext<AppDbContext>(options =>
        {
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
                npgsql.MaxBatchSize(100);
            });
            options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
        });

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<ISessionRepository, SessionRepository>();
        services.AddScoped<IRegionRepository, RegionRepository>();
        services.AddScoped<INationalityRepository, NationalityRepository>();
        services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        services.AddScoped<IMediaRepository, MediaRepository>();
        services.AddScoped<ICatalogOptionRepository, CatalogOptionRepository>();
        services.AddScoped<IHotelRepository, HotelRepository>();
        services.AddScoped<ITourRepository, TourRepository>();
        services.AddScoped<IGuideRepository, GuideRepository>();
        services.AddScoped<IDiningRepository, DiningRepository>();
        services.AddScoped<IWellnessRepository, WellnessRepository>();
        services.AddScoped<INightlifeRepository, NightlifeRepository>();
        services.AddScoped<IGroundTransportRepository, GroundTransportRepository>();
        services.AddScoped<IRetailRepository, RetailRepository>();
        services.AddScoped<IEventOrganizerRepository, EventOrganizerRepository>();
        services.AddScoped<IRegionalTipRepository, RegionalTipRepository>();
        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<IEnquiryRepository, EnquiryRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IAuditRepository, AuditRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<IIdempotencyRepository, IdempotencyRepository>();

        services.AddHostedService<BookingExpiryBackgroundService>();
        services.AddHostedService<EmailOutboxBackgroundService>();

        services.AddHealthChecks()
            .AddDbContextCheck<AppDbContext>("database", tags: ["ready"]);

        return services;
    }
}
