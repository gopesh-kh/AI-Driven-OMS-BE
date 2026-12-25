using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Authorized catalog workflows.</summary>
[ApiController]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
[Authorize]
[Route(ApiConstants.CatalogRoute)]
public sealed class CatalogController(ICatalogService service) : ControllerBase
{
    /// <summary>Search by product name or SKU.</summary>
    [HttpGet]
    [ProducesResponseType<IEnumerable<ProductView>>(StatusCodes.Status200OK)]
    public Task<IEnumerable<ProductView>> List(string? search) => service.List(search);

    /// <summary>Add a unique SKU.</summary>
    [HttpPost]
    [Authorize(Roles = "Administrator")]
    [ProducesResponseType<IdentifierResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(ProductInput input) =>
        StatusCode(StatusCodes.Status201Created, new IdentifierResponse(await service.Save(input, null)));

    /// <summary>Update pricing or classification.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Administrator")]
    [ProducesResponseType<IdentifierResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Edit(Guid id, ProductInput input) =>
        Ok(new IdentifierResponse(await service.Save(input, id)));

    /// <summary>Set safety, reorder and maximum stock levels.</summary>
    [HttpPut("limits")]
    [Authorize(Roles = "Administrator")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Limits(Thresholds input)
    {
        await service.Limits(input);
        return NoContent();
    }
}
