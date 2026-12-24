using Inventory.Api.Helpers;
using Serilog;

namespace Inventory.Api;

/// <summary>Composes the inventory API and its request pipeline.</summary>
public static partial class Startup
{
    /// <summary>Registers application dependencies and OpenAPI documentation.</summary>
    public static void ConfigureServices(WebApplicationBuilder builder)
    {
        builder.Logging.ClearProviders();
        builder.Logging.AddSerilog(new LoggerConfiguration()
            .ReadFrom.Configuration(builder.Configuration)
            // Framework request logs may include raw query strings and credentials.
            .Filter.ByIncludingOnly(Serilog.Filters.Matching.FromSource("Inventory.Api"))
            .CreateLogger(), dispose: true);

        builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);
        builder.Services.AddHsts(options =>
        {
            options.MaxAge = TimeSpan.FromDays(365);
            options.IncludeSubDomains = true;
        });
        builder.Services.AddInventory(builder.Configuration);
        builder.AddAccounts();
        builder.Services.AddProblemDetails();
        builder.Services.AddScoped<Scope>();
        builder.Services.AddControllers(options => options.Filters.Add<WorkflowFilter>());
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(options => options.IncludeXmlComments(
            Path.ChangeExtension(typeof(Startup).Assembly.Location, ".xml"),
            includeControllerXmlComments: true));
    }

    /// <summary>Wraps handled failures in the same diagnostic scope as successes.</summary>
    public static void Configure(WebApplication app)
    {
        app.Lifetime.ApplicationStarted.Register(
            () => Started(app.Logger, app.Environment.EnvironmentName));
        app.UseMiddleware<Middleware.SecurityHeadersMiddleware>();
        app.UseRouting();
        app.UseMiddleware<Middleware.RequestLogMiddleware>(
            app.Configuration.GetValue<TimeSpan>("Logging:SlowRequestThreshold"));
        app.UseExceptionHandler();
        if (app.Environment.IsEnvironment("Local"))
        {
            app.UseSwagger();
            app.UseSwaggerUI();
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
