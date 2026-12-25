using Inventory.Api.Helpers;
using Inventory.Api.Persistence;
using Inventory.Api.Services;
using Inventory.Api.Services.Interfaces;

namespace Inventory.Api.Extensions;

internal static class ServiceCollectionServiceExtensions
{
    internal static IServiceCollection RegisterServices(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<Scope>();
        services.AddSingleton<ContactProtection>();
        services.AddScoped<Repositories.ContactMigration>();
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
        services.AddSingleton<INarrativeProvider, GeminiProvider>();
        services.AddSingleton<INarrativeProvider, OpenAiProvider>();
        services.AddSingleton<NarrativeService>();
        services.AddScoped<IAiService, AiService>();
        services.AddScoped<IHealthService, HealthService>();
        services.AddHostedService<DatabaseWarmupService>();
        return services;
    }
}
