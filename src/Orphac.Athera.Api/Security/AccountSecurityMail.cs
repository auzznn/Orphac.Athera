using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace Orphac.Athera.Api.Security;

/// <summary>
/// Account-security outbound mail channel. Implementations must deliver over
/// a secured transport and never log recipient addresses or credential
/// material. Tests substitute a capturing double; the SMTP implementation
/// fails closed when not configured.
/// </summary>
public interface IAccountSecurityMail
{
    Task<bool> SendAsync(string toEmail, string subject, string body, CancellationToken ct);
}

public sealed class AccountMailOptions
{
    public string? SmtpHost { get; init; }
    public int SmtpPort { get; init; } = 587;
    public string? SmtpUsername { get; init; }
    public string? SmtpPassword { get; init; }
    public string? FromAddress { get; init; }
}

/// <summary>
/// Local SMTP sender over System.Net.Mail with TLS always on. Credentials
/// come only from configuration; an unconfigured host or sender reports
/// failure so endpoints answer 503 rather than silently dropping mail.
/// </summary>
public sealed class SmtpAccountSecurityMail(IOptions<AccountMailOptions> options)
    : IAccountSecurityMail
{
    public async Task<bool> SendAsync(string toEmail, string subject, string body, CancellationToken ct)
    {
        var config = options.Value;
        if (string.IsNullOrWhiteSpace(config.SmtpHost)
            || string.IsNullOrWhiteSpace(config.FromAddress)
            || string.IsNullOrWhiteSpace(toEmail))
        {
            return false;
        }

        try
        {
            using var message = new MailMessage(config.FromAddress, toEmail, subject, body);
            using var client = new SmtpClient(config.SmtpHost, config.SmtpPort)
            {
                EnableSsl = true,
                DeliveryMethod = SmtpDeliveryMethod.Network
            };
            if (!string.IsNullOrWhiteSpace(config.SmtpUsername))
            {
                client.Credentials = new NetworkCredential(
                    config.SmtpUsername, config.SmtpPassword ?? string.Empty);
            }

            await client.SendMailAsync(message, ct);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Recipient and credentials are deliberately never logged.
            return false;
        }
    }
}
