namespace Idtp.Entity.Common;

public readonly record struct AppError(
    ErrorType Type,
    string Code,
    string Message,
    IReadOnlyDictionary<string, string[]>? FieldErrors = null)
{
    public static AppError Validation(
        string code,
        string message,
        IReadOnlyDictionary<string, string[]>? fieldErrors = null) =>
        new(ErrorType.Validation, code, message, fieldErrors);

    public static AppError Unauthorized(string code, string message) =>
        new(ErrorType.Unauthorized, code, message);

    public static AppError Forbidden(string code, string message) =>
        new(ErrorType.Forbidden, code, message);

    public static AppError NotFound(string code, string message) =>
        new(ErrorType.NotFound, code, message);

    public static AppError Conflict(string code, string message) =>
        new(ErrorType.Conflict, code, message);

    public static AppError RateLimited(string code, string message) =>
        new(ErrorType.RateLimited, code, message);

    public static AppError Unavailable(string code, string message) =>
        new(ErrorType.Unavailable, code, message);
}
