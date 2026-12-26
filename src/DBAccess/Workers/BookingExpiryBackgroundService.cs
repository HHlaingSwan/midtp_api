using Idtp.DBAccess.Context;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Idtp.DBAccess.Workers;

internal sealed partial class BookingExpiryBackgroundService(
    IServiceScopeFactory scopeFactory,
    IClock clock,
    ILogger<BookingExpiryBackgroundService> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(PollInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                if (!await dbContext.Database.CanConnectAsync(stoppingToken))
                {
                    continue;
                }

                var now = clock.UtcNow;
                var bookingRepo = scope.ServiceProvider.GetRequiredService<IBookingRepository>();
                var expiredCount = await bookingRepo.ExpireOverduePendingAsync(now, stoppingToken);
                if (expiredCount > 0)
                {
                    LogExpiredBookings(logger, expiredCount);
                }

                var idempotencyRepo = scope.ServiceProvider.GetRequiredService<IIdempotencyRepository>();
                await idempotencyRepo.PurgeExpiredAsync(now, stoppingToken);

                var emailRetentionCutoff = now.AddDays(-30);
                await dbContext.EmailOutboxMessages
                    .Where(e => e.Status == EmailOutboxStatus.Sent && e.SentAt != null && e.SentAt < emailRetentionCutoff)
                    .ExecuteDeleteAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                LogExpirySweepFailed(logger, ex);
            }
        }
    }

    [LoggerMessage(EventId = 3001, Level = LogLevel.Information, Message = "Expired {Count} overdue pending booking request(s).")]
    private static partial void LogExpiredBookings(ILogger logger, int count);

    [LoggerMessage(EventId = 3002, Level = LogLevel.Warning, Message = "Booking expiry sweep failed; will retry next cycle.")]
    private static partial void LogExpirySweepFailed(ILogger logger, Exception exception);
}
