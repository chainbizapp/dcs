namespace DCS.Application.Common.Models;

/// <summary>
/// Discriminated-union result type used by Application layer use cases.
/// </summary>
public class Result<T>
{
    public bool IsSuccess { get; }
    public T? Value { get; }
    public string? Error { get; }
    public ResultErrorType ErrorType { get; }

    private Result(T value)
    {
        IsSuccess = true;
        Value     = value;
    }

    private Result(string error, ResultErrorType errorType)
    {
        IsSuccess  = false;
        Error      = error;
        ErrorType  = errorType;
    }

    public static Result<T> Ok(T value)                                    => new(value);
    public static Result<T> Failure(string error)                          => new(error, ResultErrorType.Validation);
    public static Result<T> NotFound(string error)                         => new(error, ResultErrorType.NotFound);
    public static Result<T> Unauthorized(string error)                     => new(error, ResultErrorType.Unauthorized);
    public static Result<T> Conflict(string error)                         => new(error, ResultErrorType.Conflict);
    public static Result<T> StorageError(string error)                     => new(error, ResultErrorType.StorageError);
}

public enum ResultErrorType
{
    Validation,
    NotFound,
    Unauthorized,
    Conflict,
    StorageError,
}
