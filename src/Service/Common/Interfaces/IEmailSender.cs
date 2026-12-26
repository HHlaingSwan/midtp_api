namespace Idtp.Service.Common.Interfaces;

public interface IEmailSender
{
    void Enqueue(
        string toEmail,
        string subject,
        string plainTextBody);

    Task SendAsync(
        string toEmail,
        string subject,
        string plainTextBody,
        CancellationToken cancellationToken = default);
}
