namespace MoneySmart.Shared.Models;

public class ApiError
{
    public string Message { get; set; } = string.Empty;
    public int StatusCode { get; set; }
    public Dictionary<string, string[]>? Errors { get; set; }

    public static ApiError FromException(Exception ex, int statusCode = 500)
    {
        return new ApiError
        {
            Message = ex.Message,
            StatusCode = statusCode
        };
    }

    public static ApiError ValidationError(Dictionary<string, string[]> errors) => new()
    {
        Message = "Validation failed.",
        StatusCode = 422,
        Errors = errors
    };
}
