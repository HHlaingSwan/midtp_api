using Idtp.Controller.Models;
using Idtp.Entity.Common;
using Idtp.Service.Dtos.Auth;
using Microsoft.AspNetCore.Mvc;

namespace Idtp.Controller.Extensions;

public static class ResultExtensions
{
    public static IActionResult ToActionResult(
        this Result result,
        ControllerBase controller,
        string? successMessage = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(controller);

        if (!result.IsSuccess)
        {
            return CreateErrorResult(result.Error!.Value);
        }

        var message = FirstNonEmpty(
            successMessage,
            result.Message,
            InferDefaultSuccessMessage(controller.HttpContext.Request.Method));

        return controller.Ok(ApiResponse.OkMessage(message));
    }

    public static IActionResult ToActionResult<T>(
        this Result<T> result,
        ControllerBase controller,
        string? successMessage = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(controller);

        if (!result.IsSuccess)
        {
            return CreateErrorResult(result.Error!.Value);
        }

        var valueMessage = result.Value is AuthMessageResponse authMsg ? authMsg.Message : null;
        var message = FirstNonEmpty(
            successMessage,
            result.Message,
            valueMessage,
            InferDefaultSuccessMessage(controller.HttpContext.Request.Method));

        return controller.Ok(ApiResponse.Ok(result.Value, message));
    }

    public static IActionResult ToCreatedResult<T>(
        this Result<T> result,
        ControllerBase controller,
        Func<T, string> locationFactory,
        string? successMessage = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(locationFactory);

        if (!result.IsSuccess)
        {
            return CreateErrorResult(result.Error!.Value);
        }

        var valueMessage = result.Value is AuthMessageResponse authMsg ? authMsg.Message : null;
        var message = FirstNonEmpty(
            successMessage,
            result.Message,
            valueMessage,
            "Created successfully.");

        return controller.Created(locationFactory(result.Value!), ApiResponse.Ok(result.Value, message));
    }

    public static ObjectResult CreateErrorResult(AppError error)
    {
        var statusCode = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.RateLimited => StatusCodes.Status429TooManyRequests,
            ErrorType.Unavailable => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status500InternalServerError
        };

        var friendlyMessage = FriendlyMessageFormatter.FormatAppError(error);

        return new ObjectResult(ApiResponse.Fail(friendlyMessage))
        {
            StatusCode = statusCode
        };
    }

    private static string InferDefaultSuccessMessage(string httpMethod) =>
        httpMethod.ToUpperInvariant() switch
        {
            "POST" => "Completed successfully.",
            "PUT" or "PATCH" => "Changes saved successfully.",
            "DELETE" => "Deleted successfully.",
            _ => "Data loaded successfully."
        };

    private static string FirstNonEmpty(params string?[] candidates)
    {
        foreach (var candidate in candidates)
        {
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                return candidate.Trim();
            }
        }

        return "Operation completed successfully.";
    }
}
