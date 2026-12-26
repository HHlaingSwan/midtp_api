using System.Diagnostics;
using System.Text;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Interfaces.Repositories;
using Idtp.Service.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Idtp.Controller.Filters;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class IdempotentAttribute : Attribute, IFilterFactory
{
    public const string HeaderName = "Idempotency-Key";
    public const string ReplayedHeaderName = "X-Idempotent-Replayed";

    public bool Required { get; init; }

    public bool IsReusable => false;

    public IFilterMetadata CreateInstance(IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);

        var repository = serviceProvider.GetRequiredService<IIdempotencyRepository>();
        var currentUser = serviceProvider.GetRequiredService<ICurrentUser>();
        var clock = serviceProvider.GetRequiredService<IClock>();

        return new IdempotencyResourceFilter(repository, currentUser, clock, Required);
    }
}

internal sealed class IdempotencyResourceFilter(
    IIdempotencyRepository repository,
    ICurrentUser currentUser,
    IClock clock,
    bool required) : IAsyncResourceFilter
{
    private const int MaxKeyLength = 128;
    private const long MaxHashableBodyBytes = 1_048_576; // 1 MB
    private static readonly TimeSpan DefaultTtl = TimeSpan.FromHours(24);
    private static readonly object ExecutedMarkerKey = new();

    public async Task OnResourceExecutionAsync(
        ResourceExecutingContext context,
        ResourceExecutionDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        var httpContext = context.HttpContext;
        if (httpContext.Items.ContainsKey(ExecutedMarkerKey))
        {
            await next();
            return;
        }

        httpContext.Items[ExecutedMarkerKey] = true;

        var request = httpContext.Request;
        if (HttpMethods.IsGet(request.Method) ||
            HttpMethods.IsHead(request.Method) ||
            HttpMethods.IsOptions(request.Method))
        {
            await next();
            return;
        }

        var effectiveRequired = required ||
            context.ActionDescriptor.EndpointMetadata
                .OfType<IdempotentAttribute>()
                .Any(a => a.Required);

        var rawKey = request.Headers.TryGetValue(IdempotentAttribute.HeaderName, out var values)
            ? values.ToString().Trim()
            : string.Empty;

        if (string.IsNullOrWhiteSpace(rawKey))
        {
            if (effectiveRequired)
            {
                await WriteProblemAsync(
                    httpContext,
                    StatusCodes.Status400BadRequest,
                    "missing_idempotency_key",
                    "Missing Idempotency-Key header",
                    $"This endpoint requires an '{IdempotentAttribute.HeaderName}' header.");
                return;
            }

            await next();
            return;
        }

        if (rawKey.Length > MaxKeyLength)
        {
            await WriteProblemAsync(
                httpContext,
                StatusCodes.Status400BadRequest,
                "invalid_idempotency_key",
                "Invalid Idempotency-Key header",
                $"'{IdempotentAttribute.HeaderName}' must not exceed {MaxKeyLength} characters.");
            return;
        }

        var ct = httpContext.RequestAborted;
        var scopeKey = currentUser.IsAuthenticated
            ? $"user:{currentUser.UserId:D}"
            : $"anon:{httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";

        var keyHash = TokenHelper.HashToken(rawKey);
        var requestHash = await ComputeRequestHashAsync(request, ct);
        var route = $"{request.Method} {request.Path}";

        var acquire = await repository.TryAcquireAsync(
            scopeKey,
            keyHash,
            route,
            requestHash,
            clock.UtcNow,
            DefaultTtl,
            ct);

        if (acquire.Status == IdempotencyAcquireStatus.ConcurrentConflict)
        {
            await WriteProblemAsync(
                httpContext,
                StatusCodes.Status409Conflict,
                "idempotency_key_in_flight",
                "Idempotency conflict",
                "A request with the same Idempotency-Key is currently being processed.");
            return;
        }

        if (acquire.Status == IdempotencyAcquireStatus.ExistingFound)
        {
            var existing = acquire.Record!;
            if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
            {
                await WriteProblemAsync(
                    httpContext,
                    StatusCodes.Status409Conflict,
                    "idempotency_key_payload_mismatch",
                    "Idempotency key reuse mismatch",
                    "This Idempotency-Key was already used for a different endpoint or request payload.");
                return;
            }

            if (!existing.IsCompleted)
            {
                await WriteProblemAsync(
                    httpContext,
                    StatusCodes.Status409Conflict,
                    "idempotency_key_in_flight",
                    "Idempotency conflict",
                    "A request with the same Idempotency-Key is currently being processed.");
                return;
            }

            var response = httpContext.Response;
            response.Headers[IdempotentAttribute.ReplayedHeaderName] = "true";
            response.StatusCode = existing.StatusCode ?? StatusCodes.Status200OK;

            if (!string.IsNullOrEmpty(existing.ResponseBody) &&
                response.StatusCode != StatusCodes.Status204NoContent)
            {
                response.ContentType = existing.ResponseContentType ?? "application/json; charset=utf-8";
                await response.WriteAsync(existing.ResponseBody, ct);
            }

            return;
        }

        var recordId = acquire.Record!.Id;
        var originalBodyStream = httpContext.Response.Body;
        using var captureStream = new MemoryStream();
        var completedSuccessfully = false;

        try
        {
            httpContext.Response.Body = captureStream;
            var executed = await next();

            captureStream.Position = 0;
            string capturedBody;
            using (var reader = new StreamReader(captureStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true))
            {
                capturedBody = await reader.ReadToEndAsync(CancellationToken.None);
            }

            captureStream.Position = 0;
            if (captureStream.Length > 0)
            {
                await captureStream.CopyToAsync(originalBodyStream, ct);
            }

            var unhandledException = executed.Exception is not null && !executed.ExceptionHandled;
            var statusCode = httpContext.Response.StatusCode;

            if (!unhandledException && statusCode is >= 200 and < 300)
            {
                await repository.CompleteAsync(
                    recordId,
                    statusCode,
                    httpContext.Response.ContentType,
                    capturedBody,
                    CancellationToken.None);
                completedSuccessfully = true;
            }
        }
        finally
        {
            httpContext.Response.Body = originalBodyStream;
            if (!completedSuccessfully)
            {
                await repository.ReleaseAsync(recordId, CancellationToken.None);
            }
        }
    }

    private static async Task<string> ComputeRequestHashAsync(HttpRequest request, CancellationToken ct)
    {
        var bodyPart = string.Empty;

        if (!request.HasFormContentType &&
            request.ContentLength is null or <= MaxHashableBodyBytes)
        {
            request.EnableBuffering();
            request.Body.Position = 0;

            using var reader = new StreamReader(
                request.Body,
                Encoding.UTF8,
                detectEncodingFromByteOrderMarks: false,
                bufferSize: 4096,
                leaveOpen: true);

            bodyPart = await reader.ReadToEndAsync(ct);
            request.Body.Position = 0;
        }

        return TokenHelper.HashToken($"{request.Method}\n{request.Path}\n{request.QueryString}\n{bodyPart}");
    }

    private static async Task WriteProblemAsync(
        HttpContext httpContext,
        int statusCode,
        string errorCode,
        string title,
        string detail)
    {
        var traceId = Activity.Current?.TraceId.ToHexString() ?? httpContext.TraceIdentifier;
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };
        problem.Extensions["error_code"] = errorCode;
        problem.Extensions["trace_id"] = traceId;

        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.ContentType = "application/problem+json";
        await httpContext.Response.WriteAsJsonAsync(problem, httpContext.RequestAborted);
    }
}
