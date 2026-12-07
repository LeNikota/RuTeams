using Microsoft.AspNetCore.Mvc;
using RuTeams.Application.Common;

namespace RuTeams.Api.Infrastructure;

public static class ResultExtensions
{
    public static IActionResult ToActionResult<T>(this ControllerBase controller, Result<T> result, int successStatus = StatusCodes.Status200OK) =>
        result.IsSuccess
            ? new ObjectResult(result.Value) { StatusCode = successStatus }
            : controller.Problem(result.Error!);

    public static IActionResult ToActionResult(this ControllerBase controller, Result result, int successStatus = StatusCodes.Status204NoContent) =>
        result.IsSuccess
            ? new StatusCodeResult(successStatus)
            : controller.Problem(result.Error!);

    private static ObjectResult Problem(this ControllerBase _, Error error) =>
        new(new ErrorResponse(error.Code, error.Message, error.Errors))
        {
            StatusCode = error.Type switch
            {
                ErrorType.Validation => StatusCodes.Status400BadRequest,
                ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
                ErrorType.Forbidden => StatusCodes.Status403Forbidden,
                ErrorType.NotFound => StatusCodes.Status404NotFound,
                _ => StatusCodes.Status409Conflict
            }
        };
}