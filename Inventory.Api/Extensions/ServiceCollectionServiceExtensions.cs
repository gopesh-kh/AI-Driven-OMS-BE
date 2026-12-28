using System.Threading.Channels;
using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Persistence;
using Inventory.Api.Services;
using Inventory.Api.Services.Interfaces;

namespace Inventory.Api.Extensions;

internal static class ServiceCollectionServiceExtensions
{
    internal static IServiceCollection RegisterServices(
        this IServiceCollection services,
        IConfiguration? configuration = null)
    {
        services.AddHttpContextAccessor();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<Scope>();
        services.AddScoped<IAdministrationService, AdministrationService>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IRuleService, RuleService>();
        services.AddScoped<ISupplierService, SupplierService>();
        services.AddScoped<IPurchaseOrderService, PurchaseOrderService>();
        services.AddScoped<IOperationsService, OperationsService>();
        services.AddScoped<IInsightsService, InsightsService>();
        services.AddHttpClient(nameof(NarrativeProvider), client =>
        {
            client.Timeout = TimeSpan.FromSeconds(5);
            client.MaxResponseContentBufferSize = 65536;
        }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
            .RemoveAllLoggers();
        services.AddHttpClient(nameof(LocalLlmProvider), client =>
        {
            client.Timeout = TimeSpan.FromSeconds(90);
            client.MaxResponseContentBufferSize = 65536;
        }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
            AllowAutoRedirect = false,
            UseProxy = false
        })
            .RemoveAllLoggers();
        services.AddSingleton<INarrativeProvider, GeminiProvider>();
        services.AddSingleton<INarrativeProvider, OpenAiProvider>();
        services.AddSingleton<INarrativeProvider, GrokProvider>();
        services.AddSingleton<INarrativeProvider, GroqProvider>();
        services.AddSingleton<INarrativeProvider, LocalLlmProvider>();
        services.AddSingleton<NarrativeService>();
        services.AddScoped<IAiService, AiService>();
        services.AddScoped<IHealthService, HealthService>();
        if (configuration is not null)
        {
            services.Configure<EmailSettings>(configuration.GetSection(EmailSettings.SectionName));
        }
        else
        {
            services.AddOptions<EmailSettings>();
        }
        services.AddSingleton(_ => Channel.CreateBounded<EmailMessage>(new BoundedChannelOptions(200)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true
        }));
        services.AddSingleton<IEmailService, EmailService>();
        services.AddHostedService<EmailDispatchService>();
        services.AddHostedService<DatabaseWarmupService>();
        return services;
    }
}
