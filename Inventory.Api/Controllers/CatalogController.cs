using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Authorized catalog workflows.</summary>
[ApiController]
[Authorize]
[Route(ApiConstants.CatalogRoute)]
public sealed class CatalogController(ICatalogService service) : ControllerBase
{
    /// <summary>Search by product name or SKU.</summary>
    [HttpGet]
    public Task<object> List(string? search) => service.List(search);

    /// <summary>Add a unique SKU.</summary>
    [HttpPost]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Create(ProductInput input) =>
        StatusCode(StatusCodes.Status201Created, new { id = await service.Save(input, null) });

    /// <summary>Update pricing or classification.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Edit(Guid id, ProductInput input) =>
        Ok(new { id = await service.Save(input, id) });

    /// <summary>Set safety, reorder and maximum stock levels.</summary>
    [HttpPut("limits")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Limits(Thresholds input)
    {
        await service.Limits(input);
        return NoContent();
    }
}
