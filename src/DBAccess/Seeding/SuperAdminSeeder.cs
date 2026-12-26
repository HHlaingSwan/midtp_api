using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Idtp.DBAccess.Seeding;

public static partial class SuperAdminSeeder
{
    public static async Task SeedIfConfiguredAsync(
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);

        await using var scope = serviceProvider.CreateAsyncScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<BootstrapAdminOptions>>().Value;
        if (!options.Enabled ||
            string.IsNullOrWhiteSpace(options.Email) ||
            string.IsNullOrWhiteSpace(options.Password))
        {
            return;
        }

        var loggerFactory = scope.ServiceProvider.GetRequiredService<ILoggerFactory>();
        var logger = loggerFactory.CreateLogger("Idtp.DBAccess.Seeding.SuperAdminSeeder");
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (!await dbContext.Database.CanConnectAsync(cancellationToken))
        {
            LogDatabaseUnavailable(logger);
            return;
        }

        var pending = await dbContext.Database.GetPendingMigrationsAsync(cancellationToken);
        if (pending.Any())
        {
            LogPendingMigrationsSkipped(logger);
            return;
        }

        if (await dbContext.Users.AnyAsync(u => u.IsSuperAdmin, cancellationToken))
        {
            return;
        }

        var normalizedEmail = options.Email.Trim().ToLowerInvariant();
        if (await dbContext.Users.AnyAsync(u => u.Email == normalizedEmail, cancellationToken))
        {
            LogEmailCollision(logger);
            return;
        }

        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var clock = scope.ServiceProvider.GetRequiredService<IClock>();

        var superAdmin = new User
        {
            Id = Guid.NewGuid(),
            Email = normalizedEmail,
            PasswordHash = hasher.Hash(options.Password),
            DisplayName = options.DisplayName,
            Audience = UserAudience.InternalStaff,
            Status = UserStatus.Active,
            IsSuperAdmin = true,
            EmailVerified = true,
            Locale = "en",
            Permissions = PlatformPermissions.All.Select(p => p.Code).ToArray(),
            CreatedAt = clock.UtcNow
        };

        dbContext.Users.Add(superAdmin);
        await dbContext.SaveChangesAsync(cancellationToken);
        LogSuperAdminSeeded(logger, superAdmin.Id);
    }

    [LoggerMessage(EventId = 1001, Level = LogLevel.Warning, Message = "Skipping superadmin seed because PostgreSQL is not reachable.")]
    private static partial void LogDatabaseUnavailable(ILogger logger);

    [LoggerMessage(EventId = 1002, Level = LogLevel.Warning, Message = "Skipping superadmin seed because database has pending EF migrations.")]
    private static partial void LogPendingMigrationsSkipped(ILogger logger);

    [LoggerMessage(EventId = 1003, Level = LogLevel.Warning, Message = "Skipping superadmin seed because configured BootstrapAdmin email already belongs to another user.")]
    private static partial void LogEmailCollision(ILogger logger);

    [LoggerMessage(EventId = 1004, Level = LogLevel.Information, Message = "Provisioned initial platform superadmin account (UserId: {UserId}).")]
    private static partial void LogSuperAdminSeeded(ILogger logger, Guid userId);
}
