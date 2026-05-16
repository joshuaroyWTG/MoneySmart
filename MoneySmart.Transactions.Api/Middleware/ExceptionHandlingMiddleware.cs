using System.Net;
using System.Text.Json;
using FluentValidation;
using MoneySmart.Shared.Models;

namespace MoneySmart.Transactions.Api.Middleware;

public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (ValidationException exception)
        {
            await HandleValidationExceptionAsync(context, exception);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Something went wrong");
            await HandleExceptionAsync(context, exception);
        }
    }

    private static async Task HandleValidationExceptionAsync(HttpContext context, ValidationException exception)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = StatusCodes.Status422UnprocessableEntity;

        var errors = exception.Errors
            .GroupBy(error => error.PropertyName)
            .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray());

        await context.Response.WriteAsJsonAsync(ApiError.ValidationError(errors), JsonOptions);
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

        var error = ApiError.FromException(exception);
        error.Message = "Something went wrong, try again";
        error.StatusCode = context.Response.StatusCode;

        await context.Response.WriteAsJsonAsync(error, JsonOptions);
    }
}
