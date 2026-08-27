using InventoryHub.Data;
using InventoryHub.Models;
using Microsoft.Extensions.Caching.Memory;

namespace InventoryHub.Services;

/// <summary>
/// Business logic for inventory operations. Read-heavy list queries are
/// cached briefly in memory; the cache key is namespaced by the store's
/// Version counter so any write instantly invalidates every cached page
/// without having to track individual keys.
/// </summary>
public class InventoryService : IInventoryService
{
    private readonly InventoryStore _store;
    private readonly IMemoryCache _cache;
    private readonly TimeSpan _cacheTtl;

    public InventoryService(InventoryStore store, IMemoryCache cache, IConfiguration config)
    {
        _store = store;
        _cache = cache;
        var ttlMs = config.GetValue<int?>("Cache:TtlMs") ?? 10_000;
        _cacheTtl = TimeSpan.FromMilliseconds(ttlMs);
    }

    public (List<InventoryItem> Items, PageMeta Meta) GetItems(InventoryQuery query)
    {
        Normalize(query);

        var cacheKey = $"inventory:v{_store.Version}:{query.CacheKey}";

        var cached = _cache.GetOrCreate<(List<InventoryItem> Items, PageMeta Meta)>(cacheKey, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = _cacheTtl;
            return BuildPage(query);
        });

        return cached;
    }

    private (List<InventoryItem> Items, PageMeta Meta) BuildPage(InventoryQuery query)
    {
        IEnumerable<InventoryItem> items = _store.GetAll();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            items = items.Where(i =>
                i.Name.ToLowerInvariant().Contains(term) ||
                i.Sku.ToLowerInvariant().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            items = items.Where(i => string.Equals(i.Category, query.Category, StringComparison.OrdinalIgnoreCase));
        }

        items = (query.SortBy.ToLowerInvariant(), query.SortDir.ToLowerInvariant()) switch
        {
            ("quantity", "desc") => items.OrderByDescending(i => i.Quantity),
            ("quantity", _) => items.OrderBy(i => i.Quantity),
            ("price", "desc") => items.OrderByDescending(i => i.Price),
            ("price", _) => items.OrderBy(i => i.Price),
            ("updatedat", "desc") => items.OrderByDescending(i => i.UpdatedAt),
            ("updatedat", _) => items.OrderBy(i => i.UpdatedAt),
            (_, "desc") => items.OrderByDescending(i => i.Name),
            _ => items.OrderBy(i => i.Name)
        };

        var materialized = items.ToList();
        var totalItems = materialized.Count;
        var totalPages = totalItems == 0 ? 1 : (int)Math.Ceiling(totalItems / (double)query.PageSize);

        var page = materialized
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToList();

        var meta = new PageMeta
        {
            Page = query.Page,
            PageSize = query.PageSize,
            TotalItems = totalItems,
            TotalPages = totalPages
        };

        return (page, meta);
    }

    private static void Normalize(InventoryQuery query)
    {
        if (query.Page < 1) query.Page = 1;
        if (query.PageSize < 1) query.PageSize = 10;
        if (query.PageSize > 100) query.PageSize = 100; // guardrail against huge payloads
    }

    public InventoryItem GetById(string id)
    {
        var item = _store.GetById(id);
        if (item is null)
        {
            throw new NotFoundException($"Inventory item '{id}' was not found.");
        }
        return item;
    }

    public InventoryItem Create(InventoryItemRequest request)
    {
        Validate(request);
        return _store.Add(request);
    }

    public InventoryItem Update(string id, InventoryItemRequest request)
    {
        Validate(request);
        var updated = _store.Update(id, request);
        if (updated is null)
        {
            throw new NotFoundException($"Inventory item '{id}' was not found.");
        }
        return updated;
    }

    public void Delete(string id)
    {
        var removed = _store.Delete(id);
        if (!removed)
        {
            throw new NotFoundException($"Inventory item '{id}' was not found.");
        }
    }

    public List<string> GetCategories() =>
        _store.GetAll()
            .Select(i => i.Category)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(c => c)
            .ToList();

    private static void Validate(InventoryItemRequest request)
    {
        var errors = new Dictionary<string, string>();

        if (string.IsNullOrWhiteSpace(request.Name))
            errors["name"] = "Name is required.";
        else if (request.Name.Length > 120)
            errors["name"] = "Name must be 120 characters or fewer.";

        if (string.IsNullOrWhiteSpace(request.Sku))
            errors["sku"] = "SKU is required.";

        if (string.IsNullOrWhiteSpace(request.Category))
            errors["category"] = "Category is required.";

        if (request.Quantity < 0)
            errors["quantity"] = "Quantity cannot be negative.";

        if (request.Price < 0)
            errors["price"] = "Price cannot be negative.";

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }
    }
}
