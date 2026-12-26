using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Idtp.Controller.Middleware;

public sealed partial class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(exception);

        var traceId = Activity.Current?.TraceId.ToHexString() ?? httpContext.TraceIdentifier;

        if (exception is DbUpdateConcurrencyException)
        {
            LogConcurrencyConflict(logger, traceId, httpContext.Request.Method, httpContext.Request.Path, exception);

            var conflictProblem = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Concurrency conflict",
                Detail = "This record was modified by another request. Please refresh and try again.",
                Instance = httpContext.Request.Path
            };
            conflictProblem.Extensions["error_code"] = "concurrency_conflict";
            conflictProblem.Extensions["trace_id"] = traceId;

            httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
            httpContext.Response.ContentType = "application/problem+json";

            await httpContext.Response.WriteAsJsonAsync(conflictProblem, cancellationToken);
            return true;
        }

        LogUnhandledException(logger, traceId, httpContext.Request.Method, httpContext.Request.Path, exception);

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "Internal server error",
            Detail = "An unexpected error occurred while processing the request.",
            Instance = httpContext.Request.Path
        };
        problem.Extensions["error_code"] = "internal_error";
        problem.Extensions["trace_id"] = traceId;

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        httpContext.Response.ContentType = "application/problem+json";

        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }

    [LoggerMessage(
        EventId = 4090,
        Level = LogLevel.Warning,
        Message = "Optimistic concurrency conflict on {Method} {Path} (TraceId: {TraceId})")]
    private static partial void LogConcurrencyConflict(
        ILogger logger,
        string traceId,
        string method,
        string path,
        Exception exception);

    [LoggerMessage(
        EventId = 5000,
        Level = LogLevel.Error,
        Message = "Unhandled exception on {Method} {Path} (TraceId: {TraceId})")]
    private static partial void LogUnhandledException(
        ILogger logger,
        string traceId,
        string method,
        string path,
        Exception exception);
}
