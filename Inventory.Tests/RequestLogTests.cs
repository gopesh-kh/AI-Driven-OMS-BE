using Inventory.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Inventory.Tests;

public sealed class RequestLogTests
{
    [Theory]
    [InlineData(301, 5, false, LogLevel.None)]
    [InlineData(200, 2000, false, LogLevel.None)]
    [InlineData(200, 999, true, LogLevel.None)]
    [InlineData(200, 1000, true, LogLevel.Warning)]
    [InlineData(404, 10, false, LogLevel.Warning)]
    [InlineData(503, 10, true, LogLevel.Error)]
    public void FiltersRoutineRequests(int status, int milliseconds, bool routed, LogLevel expected)
    {
        Assert.Equal(expected, RequestLogMiddleware.SelectLevel(status,
            TimeSpan.FromMilliseconds(milliseconds), TimeSpan.FromSeconds(1), routed));
    }

    [Fact]
    public async Task LogsCorrelationWithoutCallerSecrets()
    {
        var context = new DefaultHttpContext { TraceIdentifier = "test-trace" };
        context.Request.Headers.Authorization = "Bearer private-token";
        context.Request.Path = "/private-id";
        context.Request.QueryString = new QueryString("?token=private-query");
        var logger = new CaptureLogger();
        var middleware = new RequestLogMiddleware(_ =>
        {
            throw new InvalidOperationException("private-exception");
        }, logger, TimeSpan.FromSeconds(1));

        await Assert.ThrowsAsync<InvalidOperationException>(() => middleware.InvokeAsync(context));

        Assert.Contains("InvalidOperationException", logger.Text);
        Assert.Contains("Trace", logger.Text);
        Assert.DoesNotContain("private-", logger.Text);
    }

    private sealed class CaptureLogger : ILogger<RequestLogMiddleware>
    {
        public string Text { get; private set; } = string.Empty;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state,
            Exception? exception, Func<TState, Exception?, string> formatter) =>
            Text += formatter(state, exception) + exception;
    }
}
