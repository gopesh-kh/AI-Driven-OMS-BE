using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Customer directory and credit limit workflows.</summary>
[ApiController]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
[Authorize]
[Route(ApiConstants.CustomersRoute)]
public sealed class CustomersController(IOperationsService service) : ControllerBase
{
    /// <summary>List customers.</summary>
    [HttpGet]
    [ProducesResponseType<IEnumerable<CustomerView>>(StatusCodes.Status200OK)]
    public Task<IEnumerable<CustomerView>> List(CancellationToken cancellationToken) =>
        service.ListCustomers(cancellationToken);

    /// <summary>Replace customer contact and credit details.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Administrator,SalesExecutive")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Edit(Guid id, CustomerInput input, CancellationToken cancellationToken)
    {
        var result = await service.EditCustomer(id, input, cancellationToken);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error!);
    }

    /// <summary>Create a customer.</summary>
    [HttpPost]
    [Authorize(Roles = "Administrator,SalesExecutive")]
    [ProducesResponseType<IdentifierResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CustomerInput input, CancellationToken cancellationToken)
    {
        var result = await service.CreateCustomer(input, cancellationToken);
        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, new IdentifierResponse(result.Value))
            : this.ToProblem(result.Error!);
    }
}
