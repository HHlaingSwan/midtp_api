using System.Diagnostics;
using Idtp.Controller.Extensions;
using Idtp.Controller.Models;
using Microsoft.AspNetCore.Diagnostics;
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

        if (exception is DbUpdateException dbException)
        {
            var (statusCode, friendlyMessage) = FriendlyMessageFormatter.FormatDatabaseException(dbException);

            if (exception is DbUpdateConcurrencyException)
            {
                LogConcurrencyConflict(logger, traceId, httpContext.Request.Method, httpContext.Request.Path, exception);
            }
            else
            {
                LogDatabaseException(logger, traceId, httpContext.Request.Method, httpContext.Request.Path, exception);
            }

            httpContext.Response.StatusCode = statusCode;
            httpContext.Response.ContentType = "application/json; charset=utf-8";
            await httpContext.Response.WriteAsJsonAsync(ApiResponse.Fail(friendlyMessage), cancellationToken);
            return true;
        }

        if (exception is TimeoutException)
        {
            LogUnhandledException(logger, traceId, httpContext.Request.Method, httpContext.Request.Path, exception);

            httpContext.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            httpContext.Response.ContentType = "application/json; charset=utf-8";
            await httpContext.Response.WriteAsJsonAsync(
                ApiResponse.Fail("The server took too long to respond. Please try again in a moment."),
                cancellationToken);
            return true;
        }

        LogUnhandledException(logger, traceId, httpContext.Request.Method, httpContext.Request.Path, exception);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        httpContext.Response.ContentType = "application/json; charset=utf-8";
        await httpContext.Response.WriteAsJsonAsync(
            ApiResponse.Fail("Something went wrong on the server while processing your request. Please try again shortly."),
            cancellationToken);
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
        EventId = 4095,
        Level = LogLevel.Warning,
        Message = "Database constraint error on {Method} {Path} (TraceId: {TraceId})")]
    private static partial void LogDatabaseException(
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
