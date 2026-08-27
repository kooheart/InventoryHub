namespace InventoryHub.Models;

/// <summary>
/// A single, consistent JSON envelope wrapping every API response
/// (success or failure) so the front end can handle them uniformly.
/// </summary>
/// <typeparam name="T">Type of the payload returned on success.</typeparam>
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public ApiError? Error { get; set; }
    public object? Meta { get; set; }

    public static ApiResponse<T> Ok(T data, object? meta = null) => new()
    {
        Success = true,
        Data = data,
        Meta = meta
    };

    public static ApiResponse<T> Fail(string message, string code = "ERROR", object? details = null) => new()
    {
        Success = false,
        Error = new ApiError { Code = code, Message = message, Details = details }
    };
}

public class ApiError
{
    public string Code { get; set; } = "ERROR";
    public string Message { get; set; } = string.Empty;
    public object? Details { get; set; }
}

/// <summary>
/// Envelope for paginated list results, returned in Meta on list endpoints.
/// </summary>
public class PageMeta
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalItems { get; set; }
    public int TotalPages { get; set; }
}
