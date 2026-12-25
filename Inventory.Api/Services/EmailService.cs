using System.Threading.Channels;
using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Services.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Inventory.Api.Services;

internal sealed partial class EmailService(
    IOptions<EmailSettings> options,
    Channel<EmailMessage> queue,
    ILogger<EmailService> logger) : IEmailService
{
    public async ValueTask QueueAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            EmailSkipped(logger, message.TemplateKind, settings.Provider);
            return;
        }

        await queue.Writer.WriteAsync(message, cancellationToken);
        EmailQueued(logger, message.TemplateKind, settings.Provider);
    }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            EmailSkipped(logger, message.TemplateKind, settings.Provider);
            return;
        }

        var mimeMessage = BuildMimeMessage(settings, message);
        using var client = new SmtpClient();
        var socketOptions = settings.UseStartTls
            ? SecureSocketOptions.StartTls
            : SecureSocketOptions.Auto;

        await client.ConnectAsync(settings.Host, settings.Port, socketOptions, cancellationToken);
        if (!string.IsNullOrWhiteSpace(settings.Username))
        {
            await client.AuthenticateAsync(settings.Username, settings.Password, cancellationToken);
        }

        await client.SendAsync(new MailKit.SendRequest(mimeMessage), cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
        EmailSent(logger, message.TemplateKind, settings.Provider);
    }

    internal static MimeMessage BuildMimeMessage(EmailSettings settings, EmailMessage message)
    {
        var mimeMessage = new MimeMessage();
        mimeMessage.From.Add(new MailboxAddress(settings.FromName, settings.FromAddress));
        mimeMessage.To.Add(MailboxAddress.Parse(message.To));
        mimeMessage.Subject = message.Subject;
        mimeMessage.Body = new BodyBuilder { HtmlBody = message.HtmlBody }.ToMessageBody();
        return mimeMessage;
    }

    [LoggerMessage(EventId = 2100, Level = LogLevel.Information, Message = "Email skipped (disabled) | Template={TemplateKind} | Provider={Provider}")]
    private static partial void EmailSkipped(ILogger logger, string templateKind, string provider);

    [LoggerMessage(EventId = 2101, Level = LogLevel.Information, Message = "Email queued | Template={TemplateKind} | Provider={Provider}")]
    private static partial void EmailQueued(ILogger logger, string templateKind, string provider);

    [LoggerMessage(EventId = 2102, Level = LogLevel.Information, Message = "Email sent | Template={TemplateKind} | Provider={Provider}")]
    private static partial void EmailSent(ILogger logger, string templateKind, string provider);
}
