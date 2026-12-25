namespace Inventory.Api.Constants;

/// <summary>Configurable SMTP settings for transactional emails (Brevo by default).</summary>
public sealed class EmailSettings
{
    /// <summary>Configuration section name in appsettings.</summary>
    public const string SectionName = "Email";

    /// <summary>Disables SMTP delivery when false (safe default for local development).</summary>
    public bool Enabled { get; set; }

    /// <summary>Provider identifier for diagnostics (e.g., Brevo, Resend, LocalSmtp).</summary>
    public string Provider { get; set; } = "Brevo";

    /// <summary>SMTP server hostname.</summary>
    public string Host { get; set; } = "smtp-relay.brevo.com";

    /// <summary>SMTP server port.</summary>
    public int Port { get; set; } = 587;

    /// <summary>Whether to upgrade the connection using STARTTLS.</summary>
    public bool UseStartTls { get; set; } = true;

    /// <summary>Sender email address.</summary>
    public string FromAddress { get; set; } = string.Empty;

    /// <summary>Sender display name.</summary>
    public string FromName { get; set; } = "Inventory OMS";

    /// <summary>SMTP login username (store in .NET User Secrets or environment variables).</summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>SMTP password / API key (store in .NET User Secrets or environment variables).</summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>Maximum delivery attempts per queued email.</summary>
    public int MaxRetries { get; set; } = 3;
}
