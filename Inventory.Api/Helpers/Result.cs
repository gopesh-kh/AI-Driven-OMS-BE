namespace Inventory.Api.Helpers;

/// <summary>Structured error returned for expected business or validation failures.</summary>
public sealed record ResultError(string Message, int StatusCode);

/// <summary>Represents the outcome of a command without throwing exceptions for expected failures.</summary>
public sealed class Result
{
    /// <summary>Creates a successful result carrying the supplied value.</summary>
    public static Result<T> Ok<T>(T value) => new(value, null);

    /// <summary>Returns a typed business failure without a payload.</summary>
    public static Result<T> Fail<T>(string message, int statusCode = StatusCodes.Status400BadRequest) =>
        new(default, new ResultError(message, statusCode));

    private Result(ResultError? error) => Error = error;

    /// <summary>Indicates whether the operation succeeded.</summary>
    public bool IsSuccess => Error is null;

    /// <summary>Failure details when <see cref="IsSuccess"/> is false.</summary>
    public ResultError? Error { get; }

    /// <summary>Creates a successful result.</summary>
    public static Result Ok() => new(null);

    /// <summary>Creates a failure result with an HTTP status code.</summary>
    public static Result Fail(string message, int statusCode = StatusCodes.Status400BadRequest) =>
        new(new ResultError(message, statusCode));
}

/// <summary>Represents the typed outcome of a query or command without throwing exceptions for expected failures.</summary>
public sealed class Result<TValue>
{
    internal Result(TValue? value, ResultError? error)
    {
        Value = value;
        Error = error;
    }

    /// <summary>Indicates whether the operation succeeded.</summary>
    public bool IsSuccess => Error is null;

    /// <summary>Result payload when <see cref="IsSuccess"/> is true.</summary>
    public TValue? Value { get; }

    /// <summary>Failure details when <see cref="IsSuccess"/> is false.</summary>
    public ResultError? Error { get; }


}
