using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Persistence;
using Inventory.Api.Repositories.Interfaces;
using Inventory.Api.Services.Interfaces;

namespace Inventory.Api.Services;

internal sealed class SupplierService(ISupplierRepository repository, Scope scope) : ISupplierService
{
    internal static SupplierScorecard ComputeScorecard(
        Guid supplierId,
        int total,
        int onTime,
        int complete)
    {
        if (total == 0)
        {
            return new SupplierScorecard(supplierId, 0, null, null, null);
        }

        var onTimePct = decimal.Round(onTime * 100m / total, 2);
        var completePct = decimal.Round(complete * 100m / total, 2);
        var overall = decimal.Round((onTimePct + completePct) / 2m, 2);
        return new SupplierScorecard(supplierId, total, onTimePct, completePct, overall);
    }

    public Task<IEnumerable<SupplierView>> List(string? search, CancellationToken cancellationToken = default) =>
        repository.ListSuppliers(search, scope.CanViewSupplierContacts, cancellationToken);

    public async Task<Guid> Save(
        SupplierInput input,
        Guid? id,
        CancellationToken cancellationToken = default)
    {
        var supplier = id.HasValue
            ? await repository.FindSupplier(id.Value, cancellationToken)
                ?? throw new WorkflowError("Supplier unavailable.", StatusCodes.Status404NotFound)
            : new Supplier
            {
                Name = string.Empty,
                ContactName = string.Empty,
                ContactEmail = string.Empty
            };

        supplier.Name = Lookup.Name(input.Name);
        supplier.ContactName = Lookup.Name(input.ContactName);
        supplier.ContactEmail = input.ContactEmail.Trim();
        supplier.LeadTimeDays = input.LeadTimeDays;

        if (!id.HasValue)
        {
            repository.AddSupplier(supplier);
        }

        await repository.Save(cancellationToken);
        return supplier.Id;
    }

    public async Task<Guid> AddPrice(
        Guid supplierId,
        SupplierPriceInput input,
        CancellationToken cancellationToken = default)
    {
        if (input.EffectiveTo.HasValue && input.EffectiveTo.Value < input.EffectiveFrom)
        {
            throw new WorkflowError("EffectiveTo must be on or after EffectiveFrom.");
        }

        _ = await repository.FindSupplier(supplierId, cancellationToken)
            ?? throw new WorkflowError("Supplier unavailable.", StatusCodes.Status404NotFound);
        _ = await repository.FindProduct(input.ProductId, cancellationToken)
            ?? throw new WorkflowError("Product unavailable.", StatusCodes.Status404NotFound);

        var price = new SupplierPrice
        {
            SupplierId = supplierId,
            ProductId = input.ProductId,
            UnitPrice = decimal.Round(input.UnitPrice, 2),
            EffectiveFrom = input.EffectiveFrom,
            EffectiveTo = input.EffectiveTo
        };
        repository.AddPrice(price);
        await repository.Save(cancellationToken);
        return price.Id;
    }

    public async Task<SupplierPriceView> EffectivePrice(
        Guid supplierId,
        Guid productId,
        DateOnly asOfDate,
        CancellationToken cancellationToken = default) =>
        await repository.ResolveEffectivePrice(supplierId, productId, asOfDate, cancellationToken)
            ?? throw new WorkflowError("No effective price found for that date.", StatusCodes.Status404NotFound);

    public async Task<SupplierScorecard> Scorecard(
        Guid supplierId,
        CancellationToken cancellationToken = default)
    {
        _ = await repository.FindSupplier(supplierId, cancellationToken)
            ?? throw new WorkflowError("Supplier unavailable.", StatusCodes.Status404NotFound);

        var (total, onTime, complete) = await repository.GetDeliveryCounts(supplierId, cancellationToken);
        return ComputeScorecard(supplierId, total, onTime, complete);
    }
}
