using System.Threading.Channels;
using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Inventory.Tests;

public sealed class EmailServiceTests
{
    [Fact]
    public void TemplatesHtmlEncodeUntrustedInput()
    {
        var html = EmailTemplates.LowStockAlert("<script>alert(1)</script>", "SKU-1", 2, 10);
        Assert.DoesNotContain("<script>", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", html, StringComparison.Ordinal);
        Assert.Contains("On hand:", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task QueueSkipsWhenDisabled()
    {
        var channel = Channel.CreateUnbounded<EmailMessage>();
        var service = new EmailService(
            Options.Create(new EmailSettings { Enabled = false }),
            channel,
            NullLogger<EmailService>.Instance);

        await service.QueueAsync(new EmailMessage(
            "user@example.test",
            "Reset password",
            EmailTemplates.PasswordReset("code-123"),
            "PasswordReset"));

        Assert.False(channel.Reader.TryRead(out _));
    }

    [Fact]
    public async Task QueueEnqueuesWhenEnabled()
    {
        var channel = Channel.CreateUnbounded<EmailMessage>();
        var service = new EmailService(
            Options.Create(new EmailSettings
            {
                Enabled = true,
                FromAddress = "noreply@example.test",
                FromName = "Inventory OMS"
            }),
            channel,
            NullLogger<EmailService>.Instance);

        await service.QueueAsync(new EmailMessage(
            "user@example.test",
            "Reset password",
            EmailTemplates.PasswordReset("code-456"),
            "PasswordReset"));

        Assert.True(channel.Reader.TryRead(out var queued));
        Assert.NotNull(queued);
        var mime = EmailService.BuildMimeMessage(
            new EmailSettings { FromAddress = "noreply@example.test", FromName = "Inventory OMS" },
            queued);
        Assert.Equal("Reset password", mime.Subject);
    }
}
