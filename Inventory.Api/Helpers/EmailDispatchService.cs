using System.Threading.Channels;
using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace Inventory.Api.Helpers;

/// <summary>Processes queued transactional emails in the background with bounded retries.</summary>
internal sealed partial class EmailDispatchService(
    Channel<EmailMessage> queue,
    IEmailService emailService,
    IOptions<EmailSettings> options,
    ILogger<EmailDispatchService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in queue.Reader.ReadAllAsync(stoppingToken))
        {
            await DeliverWithRetriesAsync(message, stoppingToken);
        }
    }

    private async Task DeliverWithRetriesAsync(EmailMessage message, CancellationToken stoppingToken)
    {
        var maxRetries = Math.Max(1, options.Value.MaxRetries);
        for (var attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                await emailService.SendAsync(message, stoppingToken);
                return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                DeliveryAttemptFailed(logger, message.TemplateKind, attempt, maxRetries, ex.GetType().Name);
                if (attempt < maxRetries)
                {
                    await Task.Delay(TimeSpan.FromSeconds(attempt * 2), stoppingToken);
                }
            }
        }
    }

    [LoggerMessage(
        EventId = 2103,
        Level = LogLevel.Warning,
        Message = "Email delivery failed | Template={TemplateKind} | Attempt={Attempt}/{MaxRetries} | Error={ErrorType}")]
    private static partial void DeliveryAttemptFailed(
        ILogger logger,
        string templateKind,
        int attempt,
        int maxRetries,
        string errorType);
}
