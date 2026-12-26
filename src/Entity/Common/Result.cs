namespace Idtp.Entity.Common;

public sealed record Result
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public AppError? Error { get; }
    public string? Message { get; }

    private Result(bool isSuccess, AppError? error, string? message = null)
    {
        IsSuccess = isSuccess;
        Error = error;
        Message = message;
    }

    public static Result Success(string? message = null) => new(true, null, message);
    public static Result Failure(AppError error) => new(false, error);
}

public sealed record Result<T>
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public T? Value { get; }
    public AppError? Error { get; }
    public string? Message { get; }

    private Result(bool isSuccess, T? value, AppError? error, string? message = null)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
        Message = message;
    }

    public static Result<T> Success(T value, string? message = null) => new(true, value, null, message);
    public static Result<T> Failure(AppError error) => new(false, default, error);

    public Result<TNew> Map<TNew>(Func<T, TNew> mapper)
    {
        ArgumentNullException.ThrowIfNull(mapper);
        return IsSuccess ? Result<TNew>.Success(mapper(Value!), Message) : Result<TNew>.Failure(Error!.Value);
    }
}
