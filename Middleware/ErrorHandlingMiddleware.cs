using System.Net;
using System.Text.Json;
using InventoryHub.Models;
using InventoryHub.Services;

namespace InventoryHub.Middleware;

/// <summary>
/// Catches every exception thrown further down the pipeline and converts it
/// into the same ApiResponse&lt;T&gt; JSON envelope the rest of the API uses,
/// so the front end never has to special-case error shapes per endpoint.
/// </summary>
public class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorHandlingMiddleware> _logger;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, response) = exception switch
        {
            NotFoundException notFound => (
                HttpStatusCode.NotFound,
                ApiResponse<object>.Fail(notFound.Message, "NOT_FOUND")),

            ValidationException validation => (
                HttpStatusCode.BadRequest,
                ApiResponse<object>.Fail(validation.Message, "VALIDATION_ERROR", validation.Errors)),

            _ => LogAndBuildServerError(exception)
        };

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var json = JsonSerializer.Serialize(response, JsonOptions);
        return context.Response.WriteAsync(json);
    }

    private (HttpStatusCode, ApiResponse<object>) LogAndBuildServerError(Exception exception)
    {
        _logger.LogError(exception, "Unhandled exception while processing request");
        return (HttpStatusCode.InternalServerError,
            ApiResponse<object>.Fail("An unexpected error occurred.", "INTERNAL_ERROR"));
    }
}
