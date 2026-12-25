namespace Inventory.Api.Dtos;

/// <summary>Represents a transactional email message queued for background delivery.</summary>
/// <param name="To">Recipient email address.</param>
/// <param name="Subject">Email subject line.</param>
/// <param name="HtmlBody">Rendered HTML message body.</param>
/// <param name="TemplateKind">Non-sensitive template identifier used for safe structured logging.</param>
public sealed record EmailMessage(
    string To,
    string Subject,
    string HtmlBody,
    string TemplateKind);
