using System.Net;
using System.Net.Mail;
using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Common.Interfaces;
using Microsoft.Extensions.Options;

namespace Idtp.DBAccess.Email;

public sealed class SmtpSettings
{
    public const string SectionName = "Smtp";

    public bool Enabled { get; init; }
    public string Host { get; init; } = "127.0.0.1";
    public int Port { get; init; } = 1025;
    public bool EnableSsl { get; init; }
    public string? Username { get; init; }
    public string? Password { get; init; }
    public string FromAddress { get; init; } = "no-reply@midtp.local";
    public string FromName { get; init; } = "MIDTP Platform";
}

internal sealed class OutboxEmailSender(
    AppDbContext dbContext,
    IClock clock) : IEmailSender
{
    public void Enqueue(
        string toEmail,
        string subject,
        string plainTextBody)
    {
        if (string.IsNullOrWhiteSpace(toEmail))
        {
            return;
        }

        var now = clock.UtcNow;
        dbContext.EmailOutboxMessages.Add(new EmailOutboxMessage
        {
            Id = Guid.NewGuid(),
            ToEmail = toEmail.Trim(),
            Subject = subject,
            Body = plainTextBody,
            Status = EmailOutboxStatus.Pending,
            Attempts = 0,
            NextAttemptAt = now,
            CreatedAt = now
        });
    }

    public async Task SendAsync(
        string toEmail,
        string subject,
        string plainTextBody,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(toEmail))
        {
            return;
        }

        Enqueue(toEmail, subject, plainTextBody);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

internal sealed class SmtpClientTransport(IOptions<SmtpSettings> options)
{
    public bool IsEnabled => options.Value.Enabled;

    public async Task DeliverAsync(
        string toEmail,
        string subject,
        string plainTextBody,
        CancellationToken cancellationToken = default)
    {
        var settings = options.Value;

        using var client = new SmtpClient(settings.Host, settings.Port)
        {
            EnableSsl = settings.EnableSsl
        };

        if (!string.IsNullOrWhiteSpace(settings.Username))
        {
            client.Credentials = new NetworkCredential(settings.Username, settings.Password);
        }

        using var message = new MailMessage
        {
            From = new MailAddress(settings.FromAddress, settings.FromName),
            Subject = subject,
            Body = plainTextBody,
            IsBodyHtml = false
        };
        message.To.Add(toEmail);

        await client.SendMailAsync(message, cancellationToken);
    }
}
