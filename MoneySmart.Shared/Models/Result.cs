namespace MoneySmart.Shared.Models;

// Wrapping service results so controllers don't have to guess what happened
public class Result<T>
{
    public bool IsSuccess { get; }
    public T? Value { get; }
    public string? Error { get; }
    public int StatusCode { get; }

    private Result(T? value, string? error, bool isSuccess, int statusCode)
    {
        Value = value;
        Error = error;
        IsSuccess = isSuccess;
        StatusCode = statusCode;
    }

    public static Result<T> Success(T value) => new(value, null, true, 200);

    public static Result<T> Created(T value) => new(value, null, true, 201);

    public static Result<T> Failure(string error, int statusCode = 400) => new(default, error, false, statusCode);

    public static Result<T> NotFound(string error) => new(default, error, false, 404);

    public static Result<T> Unauthorized(string error) => new(default, error, false, 401);
}
