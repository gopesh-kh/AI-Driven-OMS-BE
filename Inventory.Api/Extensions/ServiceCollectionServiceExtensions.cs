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
        services.AddScoped<IAdministrationService, AdministrationService>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IRuleService, RuleService>();
        services.AddScoped<ISupplierService, SupplierService>();
        services.AddScoped<IPurchaseOrderService, PurchaseOrderService>();
        services.AddScoped<IOperationsService, OperationsService>();
        services.AddScoped<IInsightsService, InsightsService>();
        services.AddScoped<IAiService, AiService>();
        services.AddScoped<IHealthService, HealthService>();
        services.AddHostedService<DatabaseWarmupService>();
        return services;
    }
}
