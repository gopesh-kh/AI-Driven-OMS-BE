using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;

namespace Inventory.Api.Middleware;

/// <summary>Reports failed requests and slow API operations without logging request data.</summary>
public sealed partial class RequestLogMiddleware(RequestDelegate next, ILogger<RequestLogMiddleware> logger,
    TimeSpan slowRequestThreshold)
{
    /// <summary>Correlates the response with its log entry without recording caller data.</summary>
    public async Task InvokeAsync(HttpContext context)
    {
        var start = Stopwatch.GetTimestamp();
        var traceId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers["X-Trace-Id"] = traceId;
            return Task.CompletedTask;
        });
        var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
        Exception? failure = null;
        try
        {
            await next(context);
            failure = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        }
        catch (Exception exception)
        {
            failure = exception;
            throw;
        }
        finally
        {
            var status = failure != null && !context.Response.HasStarted
                ? StatusCodes.Status500InternalServerError
                : context.Response.StatusCode;
            var elapsed = Stopwatch.GetElapsedTime(start);
            var level = SelectLevel(status, elapsed, slowRequestThreshold, route is not null);
            if (level != LogLevel.None && logger.IsEnabled(level))
            {
                // Only server-defined route templates are safe to include.
                var operation = route ?? "Non-routed request";
                var elapsedMs = elapsed.TotalMilliseconds;
                var reason = failure?.GetType().Name ?? (status >= StatusCodes.Status400BadRequest
                    ? Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(status)
                    : "Slow request");
                Completed(logger, level, operation, status, elapsedMs, traceId, reason);
            }
        }
    }

    internal static LogLevel SelectLevel(int status, TimeSpan elapsed, TimeSpan threshold, bool routed) =>
        status switch
        {
            >= StatusCodes.Status500InternalServerError => LogLevel.Error,
            >= StatusCodes.Status400BadRequest => LogLevel.Warning,
            _ when routed && threshold > TimeSpan.Zero && elapsed >= threshold => LogLevel.Warning,
            _ => LogLevel.None
        };

    [LoggerMessage(EventId = 1001, Message = "{Endpoint} | {StatusCode} {Reason} | {ElapsedMs:F0} ms | Trace {TraceId}")]
    private static partial void Completed(ILogger logger, LogLevel level, string endpoint,
        int statusCode, double elapsedMs, string traceId, string reason);
}
