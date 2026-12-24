using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

/// <summary>Customer directory and credit limit workflows.</summary>
[ApiController]
[Authorize]
[Route(ApiConstants.CustomersRoute)]
public sealed class CustomersController(IOperationsService service) : ControllerBase
{
    /// <summary>List customers.</summary>
    [HttpGet]
    public Task<object> List(CancellationToken cancellationToken) =>
        service.ListCustomers(cancellationToken);

    /// <summary>Create a customer.</summary>
    [HttpPost]
    [Authorize(Roles = "Administrator,SalesExecutive")]
    public async Task<IActionResult> Create(CustomerInput input, CancellationToken cancellationToken)
    {
        var result = await service.CreateCustomer(input, cancellationToken);
        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, new { id = result.Value })
            : this.ToProblem(result.Error!);
    }
}
