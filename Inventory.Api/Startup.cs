using System.Text.Json.Serialization;
using Inventory.Api.Constants;
using Inventory.Api.Extensions;
using Inventory.Api.Helpers;
using Inventory.Api.Middleware;
using Serilog;

namespace Inventory.Api;

/// <summary>Composes the inventory API and its request pipeline.</summary>
public static partial class Startup
{
    /// <summary>Registers application dependencies and OpenAPI documentation.</summary>
    public static void ConfigureServices(WebApplicationBuilder builder)
    {
        builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);
        builder.Logging.ClearProviders();
        builder.Logging.AddSerilog(new LoggerConfiguration()
            .ReadFrom.Configuration(builder.Configuration)
            // Keep application logs and hosting lifetime events while suppressing raw HTTP/SQL traffic.
            .Filter.ByIncludingOnly(logEvent =>
                Serilog.Filters.Matching.FromSource("Inventory.Api")(logEvent)
                || Serilog.Filters.Matching.FromSource("Microsoft.Hosting.Lifetime")(logEvent))
            .CreateLogger(), dispose: true);

        builder.Services.AddHsts(options =>
        {
            options.MaxAge = TimeSpan.FromDays(365);
            options.IncludeSubDomains = true;
        });

        builder.Services.Configure<RouteOptions>(options => options.LowercaseUrls = true);
        builder.Services
            .RegisterInventoryPersistence(builder.Configuration)
            .RegisterRepositories()
            .RegisterServices(builder.Configuration)
            .RegisterSwagger();

        builder.AddAccounts();
        builder.Services.AddProblemDetails();
        builder.Services
            .AddControllers(options => options.Filters.Add<WorkflowFilter>())
            .AddJsonOptions(options =>
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
    }

    /// <summary>Wraps handled failures in the same diagnostic scope as successes.</summary>
    public static void Configure(WebApplication app)
    {
        app.Lifetime.ApplicationStarted.Register(
            () => Started(app.Logger, app.Environment.EnvironmentName));

        app.UseMiddleware<SecurityHeadersMiddleware>();
        app.UseRouting();
        app.UseMiddleware<RequestLogMiddleware>(
            app.Configuration.GetValue<TimeSpan>("Diagnostics:SlowRequestThreshold"));
        app.UseExceptionHandler();

        if(app.Environment.IsEnvironment("Local"))
        {
            app.UseSwagger();
            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint(SwaggerConstants.Endpoint, SwaggerConstants.Title);
                options.DisplayRequestDuration();
            });
        }
        else
        {
            app.UseHsts();
            app.UseHttpsRedirection();
        }

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
    }

    [LoggerMessage(EventId = 1000, Level = LogLevel.Information, Message = "Inventory API ready ({Environment})")]
    private static partial void Started(Microsoft.Extensions.Logging.ILogger logger, string environment);
}
