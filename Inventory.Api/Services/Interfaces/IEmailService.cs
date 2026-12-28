using Inventory.Api.Dtos;

namespace Inventory.Api.Services.Interfaces;

/// <summary>Queues and delivers transactional emails without blocking API requests.</summary>
public interface IEmailService
{
    /// <summary>Enqueues an email for asynchronous background delivery.</summary>
    ValueTask QueueAsync(EmailMessage message, CancellationToken cancellationToken = default);

    /// <summary>Delivers a single email through the configured SMTP provider.</summary>
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
