namespace Idtp.Controller.Models;

/// <summary>
/// Unified API response envelope returned by all JSON endpoints.
/// </summary>
public sealed record ApiResponse<T>(
    bool Success,
    string Message,
    T? Data);

public static class ApiResponse
{
    public static ApiResponse<T> Ok<T>(T? data, string message = "Request completed successfully.") =>
        new(true, message, data);

    public static ApiResponse<object?> OkMessage(string message = "Operation completed successfully.") =>
        new(true, message, null);

    public static ApiResponse<object?> Fail(string message) =>
        new(false, message, null);
}
