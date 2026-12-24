using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Helpers;

internal static class ResultActionExtensions
{
    internal static IActionResult ToProblem(this ControllerBase controller, ResultError error) =>
        new ObjectResult(new ProblemDetails
        {
            Status = error.StatusCode,
            Title = error.Message,
            Extensions = { ["traceId"] = controller.HttpContext.TraceIdentifier }
        })
        {
            StatusCode = error.StatusCode
        };
}
