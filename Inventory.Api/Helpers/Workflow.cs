using System.Security.Claims;
using Inventory.Api.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Helpers;

internal sealed class WorkflowError(string message, int status = 400) : Exception(message)
{
    internal int Status => status;
}

internal sealed class WorkflowFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        var error = context.Exception switch
        {
            WorkflowError known => known,
            InvalidOperationException { InnerException: Microsoft.Data.SqlClient.SqlException { Number: 1205 or 3960 } }
                or Microsoft.Data.SqlClient.SqlException { Number: 1205 or 3960 } or DbUpdateException => new WorkflowError(
                "Conflict. Reload and check for duplicate or stale values.",
                StatusCodes.Status409Conflict),
            _ => null
        };
        if (error is null)
        {
            return;
        }

        context.Result = ResultActionExtensions.ToProblem(context.HttpContext, new ResultError(error.Message, error.Status));
        context.ExceptionHandled = true;
    }
}

internal sealed class Scope(IHttpContextAccessor accessor)
{
    private ClaimsPrincipal User => accessor.HttpContext!.User;

    internal bool CanViewSupplierContacts => User.IsInRole(nameof(AccessRole.Admin)) || User.IsInRole(nameof(AccessRole.Buyer));

    internal bool CanViewCustomerContacts => User.IsInRole(nameof(AccessRole.Admin)) || User.IsInRole(nameof(AccessRole.Seller));

    internal string Actor => User.FindFirst("sub")!.Value;

    internal Guid? Warehouse => User.IsInRole(nameof(AccessRole.WarehouseAdmin))
        ? RequireWarehouse(User.FindFirst("warehouse")?.Value)
        : null;

    internal static Guid RequireWarehouse(string? claim) =>
        Guid.TryParse(claim, out var warehouse) && warehouse != Guid.Empty
            ? warehouse
            : throw new WorkflowError("Warehouse assignment required.", StatusCodes.Status403Forbidden);

    internal void Demand(Guid warehouse)
    {
        if (Warehouse is { } assigned && assigned != warehouse)
        {
            throw new WorkflowError("Warehouse access denied.", StatusCodes.Status403Forbidden);
        }
    }
}

internal static class Lookup
{
    internal static string Name(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > 100)
        {
            throw new WorkflowError("Enter a name up to 100 characters.");
        }

        return value.Trim();
    }
}
