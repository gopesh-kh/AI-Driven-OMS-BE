using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Supplier directory, price lists and delivery scorecards.</summary>
[ApiController]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
[Authorize]
[Route(ApiConstants.SuppliersRoute)]
public sealed class SuppliersController(ISupplierService service) : ControllerBase
{
    /// <summary>Search suppliers by name or contact.</summary>
    [HttpGet]
    [ProducesResponseType<IEnumerable<SupplierView>>(StatusCodes.Status200OK)]
    public Task<IEnumerable<SupplierView>> List(string? search, CancellationToken cancellationToken) =>
        service.List(search, cancellationToken);

    /// <summary>Create a supplier record.</summary>
    [HttpPost]
    [Authorize(Roles = "Administrator,ProcurementOfficer")]
    [ProducesResponseType<IdentifierResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(
        SupplierInput input,
        CancellationToken cancellationToken) =>
        StatusCode(
            StatusCodes.Status201Created,
            new IdentifierResponse(await service.Save(input, null, cancellationToken)));

    /// <summary>Update supplier details and lead time.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Administrator,ProcurementOfficer")]
    [ProducesResponseType<IdentifierResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(
        Guid id,
        SupplierInput input,
        CancellationToken cancellationToken) =>
        Ok(new IdentifierResponse(await service.Save(input, id, cancellationToken)));

    /// <summary>Add an effective-dated price entry for a supplier product.</summary>
    [HttpPost("{id:guid}/prices")]
    [Authorize(Roles = "Administrator,ProcurementOfficer")]
    [ProducesResponseType<IdentifierResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> AddPrice(
        Guid id,
        SupplierPriceInput input,
        CancellationToken cancellationToken) =>
        StatusCode(
            StatusCodes.Status201Created,
            new IdentifierResponse(await service.AddPrice(id, input, cancellationToken)));

    /// <summary>Resolve the effective price for a supplier and product on the specified date.</summary>
    [HttpGet("{id:guid}/prices/effective")]
    [ProducesResponseType<SupplierPriceView>(StatusCodes.Status200OK)]
    public Task<SupplierPriceView> EffectivePrice(
        Guid id,
        Guid productId,
        DateOnly asOfDate,
        CancellationToken cancellationToken) =>
        service.EffectivePrice(id, productId, asOfDate, cancellationToken);

    /// <summary>Retrieve delivery scorecard metrics. Scores are null when no delivery data exists.</summary>
    [HttpGet("{id:guid}/scorecard")]
    [ProducesResponseType<SupplierScorecard>(StatusCodes.Status200OK)]
    public Task<SupplierScorecard> Scorecard(
        Guid id,
        CancellationToken cancellationToken) =>
        service.Scorecard(id, cancellationToken);
}
