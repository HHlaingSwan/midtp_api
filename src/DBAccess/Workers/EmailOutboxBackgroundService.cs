using Idtp.DBAccess.Context;
using Idtp.DBAccess.Email;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Idtp.DBAccess.Workers;

internal sealed partial class EmailOutboxBackgroundService(
    IServiceScopeFactory scopeFactory,
    SmtpClientTransport transport,
    IClock clock,
    ILogger<EmailOutboxBackgroundService> logger) : BackgroundService
{
    private const int BatchSize = 20;
    private const int MaxAttempts = 5;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromSeconds(60);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(PollInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            if (!transport.IsEnabled)
            {
                continue;
            }

            try
            {
                await DispatchDueBatchAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                LogOutboxCycleFailed(logger, ex);
            }
        }
    }

    private async Task DispatchDueBatchAsync(CancellationToken stoppingToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (!await dbContext.Database.CanConnectAsync(stoppingToken))
        {
            return;
        }

        var now = clock.UtcNow;
        var candidateIds = await dbContext.EmailOutboxMessages
            .Where(e => e.Status == EmailOutboxStatus.Pending
                && e.NextAttemptAt <= now
                && (e.LeasedUntil == null || e.LeasedUntil < now))
            .OrderBy(e => e.NextAttemptAt)
            .Take(BatchSize)
            .Select(e => e.Id)
            .ToArrayAsync(stoppingToken);

        if (candidateIds.Length == 0)
        {
            return;
        }

        // Batch-claim all due candidate messages in 1 single set-based UPDATE + 1 batch SELECT
        var claimNow = clock.UtcNow;
        var leaseToken = Guid.NewGuid();
        var leaseUntil = claimNow.Add(LeaseDuration);

        var claimedCount = await dbContext.EmailOutboxMessages
            .Where(e => candidateIds.Contains(e.Id)
                && e.Status == EmailOutboxStatus.Pending
                && e.NextAttemptAt <= claimNow
                && (e.LeasedUntil == null || e.LeasedUntil < claimNow))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(e => e.LeasedUntil, leaseUntil)
                    .SetProperty(e => e.LeaseToken, leaseToken)
                    .SetProperty(e => e.Attempts, e => e.Attempts + 1),
                stoppingToken);

        if (claimedCount == 0)
        {
            return;
        }

        var claimedMessages = await dbContext.EmailOutboxMessages
            .AsNoTracking()
            .Where(e => e.LeaseToken == leaseToken)
            .OrderBy(e => e.NextAttemptAt)
            .ToListAsync(stoppingToken);

        var sentIds = new List<Guid>(claimedMessages.Count);

        foreach (var message in claimedMessages)
        {
            var id = message.Id;
            try
            {
                await transport.DeliverAsync(message.ToEmail, message.Subject, message.Body, stoppingToken);
                sentIds.Add(id);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                var errorSummary = $"{ex.GetType().Name}: {ex.Message}";
                if (errorSummary.Length > 500)
                {
                    errorSummary = errorSummary[..500];
                }

                if (message.Attempts >= MaxAttempts)
                {
                    await dbContext.EmailOutboxMessages
                        .Where(e => e.Id == id && e.LeaseToken == leaseToken)
                        .ExecuteUpdateAsync(
                            setters => setters
                                .SetProperty(e => e.Status, EmailOutboxStatus.Failed)
                                .SetProperty(e => e.LeasedUntil, (DateTimeOffset?)null)
                                .SetProperty(e => e.LeaseToken, (Guid?)null)
                                .SetProperty(e => e.LastError, errorSummary),
                            CancellationToken.None);

                    LogEmailDeadLettered(logger, message.Id, message.Subject, message.Attempts, ex);
                }
                else
                {
                    var retryDelay = message.Attempts switch
                    {
                        1 => TimeSpan.FromSeconds(30),
                        2 => TimeSpan.FromMinutes(2),
                        3 => TimeSpan.FromMinutes(10),
                        _ => TimeSpan.FromMinutes(30)
                    };
                    var nextAttempt = clock.UtcNow.Add(retryDelay);

                    await dbContext.EmailOutboxMessages
                        .Where(e => e.Id == id && e.LeaseToken == leaseToken)
                        .ExecuteUpdateAsync(
                            setters => setters
                                .SetProperty(e => e.NextAttemptAt, nextAttempt)
                                .SetProperty(e => e.LeasedUntil, (DateTimeOffset?)null)
                                .SetProperty(e => e.LeaseToken, (Guid?)null)
                                .SetProperty(e => e.LastError, errorSummary),
                            CancellationToken.None);

                    LogEmailRetryScheduled(logger, message.Id, message.Subject, message.Attempts, MaxAttempts, ex);
                }
            }
        }

        if (sentIds.Count > 0)
        {
            var sentAt = clock.UtcNow;
            await dbContext.EmailOutboxMessages
                .Where(e => sentIds.Contains(e.Id) && e.LeaseToken == leaseToken)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(e => e.Status, EmailOutboxStatus.Sent)
                        .SetProperty(e => e.SentAt, sentAt)
                        .SetProperty(e => e.LeasedUntil, (DateTimeOffset?)null)
                        .SetProperty(e => e.LeaseToken, (Guid?)null)
                        .SetProperty(e => e.LastError, (string?)null),
                    CancellationToken.None);
        }
    }

    [LoggerMessage(
        EventId = 2010,
        Level = LogLevel.Warning,
        Message = "Email outbox message {MessageId} ('{Subject}') failed attempt {Attempt}/{MaxAttempts}; scheduled retry.")]
    private static partial void LogEmailRetryScheduled(
        ILogger logger,
        Guid messageId,
        string subject,
        int attempt,
        int maxAttempts,
        Exception exception);

    [LoggerMessage(
        EventId = 2011,
        Level = LogLevel.Error,
        Message = "Email outbox message {MessageId} ('{Subject}') exhausted {Attempts} attempts and was marked Failed.")]
    private static partial void LogEmailDeadLettered(
        ILogger logger,
        Guid messageId,
        string subject,
        int attempts,
        Exception exception);

    [LoggerMessage(
        EventId = 2012,
        Level = LogLevel.Warning,
        Message = "Email outbox background dispatch cycle failed; will retry next tick.")]
    private static partial void LogOutboxCycleFailed(
        ILogger logger,
        Exception exception);
}
