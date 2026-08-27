namespace InventoryHub.Models;

/// <summary>
/// Query parameters accepted by GET /api/inventory. Binding this as a single
/// object (rather than five separate [FromQuery] parameters) keeps the
/// controller action signature clean and makes the cache key trivial to build.
/// </summary>
public class InventoryQuery
{
    public string? Search { get; set; }
    public string? Category { get; set; }
    public string SortBy { get; set; } = "name";       // name | quantity | price | updatedAt
    public string SortDir { get; set; } = "asc";        // asc | desc
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;

    public string CacheKey =>
        $"{Search?.ToLowerInvariant()}|{Category?.ToLowerInvariant()}|{SortBy}|{SortDir}|{Page}|{PageSize}";
}
