using Inventory.Api.Dtos;

namespace Inventory.Api.Services.Interfaces;

/// <summary>Supplier directory, effective-dated pricing and delivery scorecard workflows.</summary>
public interface ISupplierService
{
    /// <summary>Search suppliers by name or contact.</summary>
    Task<IEnumerable<SupplierView>> List(string? search, CancellationToken cancellationToken = default);

    /// <summary>Create or update a supplier record.</summary>
    Task<Guid> Save(SupplierInput input, Guid? id, CancellationToken cancellationToken = default);

    /// <summary>Add an effective-dated unit price entry for a supplier and product.</summary>
    Task<Guid> AddPrice(
        Guid supplierId,
        SupplierPriceInput input,
        CancellationToken cancellationToken = default);

    /// <summary>Resolve the effective unit price for a supplier and product on a specific date.</summary>
    Task<SupplierPriceView> EffectivePrice(
        Guid supplierId,
        Guid productId,
        DateOnly asOfDate,
        CancellationToken cancellationToken = default);

    /// <summary>Compute delivery performance scorecard. Score fields are null when no deliveries exist.</summary>
    Task<SupplierScorecard> Scorecard(Guid supplierId, CancellationToken cancellationToken = default);
}
