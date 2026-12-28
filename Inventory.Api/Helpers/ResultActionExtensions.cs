using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Helpers;

internal static class ResultActionExtensions
{
    internal static IActionResult ToProblem(this ControllerBase controller, ResultError error) =>
        ToProblem(controller.HttpContext, error);

    internal static ObjectResult ToProblem(HttpContext context, ResultError error) =>
        new ObjectResult(new ProblemDetails
        {
            Status = error.StatusCode,
            Title = error.Message,
            Extensions = { ["traceId"] = context.TraceIdentifier }
        })
        {
            StatusCode = error.StatusCode
        };
}
