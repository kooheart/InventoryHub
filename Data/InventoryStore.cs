using System.Collections.Concurrent;
using System.Text.Json;
using InventoryHub.Models;

namespace InventoryHub.Data;

/// <summary>
/// Simple persistence layer for the demo app: keeps inventory items in memory
/// for fast reads and writes a JSON snapshot to disk after every mutation so
/// data survives a restart. In a production system this would be swapped for
/// a real database (e.g. SQL Server via EF Core) behind the same interface.
/// </summary>
public class InventoryStore
{
    private readonly ConcurrentDictionary<string, InventoryItem> _items = new();
    private readonly string _dataFilePath;
    private readonly object _writeLock = new();
    private int _nextId = 1;

    // Bumped on every write so the service layer can cheaply invalidate cached
    // query results without tracking individual cache keys.
    public int Version { get; private set; }

    public InventoryStore(IWebHostEnvironment env)
    {
        var dataDir = Path.Combine(env.ContentRootPath, "Data");
        Directory.CreateDirectory(dataDir);
        _dataFilePath = Path.Combine(dataDir, "inventory.runtime.json");

        Load();
    }

    private void Load()
    {
        var sourceFile = File.Exists(_dataFilePath)
            ? _dataFilePath
            : Path.Combine(Path.GetDirectoryName(_dataFilePath)!, "inventory.seed.json");

        if (!File.Exists(sourceFile))
        {
            return;
        }

        var json = File.ReadAllText(sourceFile);
        var items = JsonSerializer.Deserialize<List<InventoryItem>>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? new List<InventoryItem>();

        foreach (var item in items)
        {
            _items[item.Id] = item;
            if (int.TryParse(item.Id, out var numericId) && numericId >= _nextId)
            {
                _nextId = numericId + 1;
            }
        }
    }

    private void Persist()
    {
        lock (_writeLock)
        {
            var json = JsonSerializer.Serialize(_items.Values.ToList(), new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(_dataFilePath, json);
            Version++;
        }
    }

    public IReadOnlyCollection<InventoryItem> GetAll() => _items.Values.ToList();

    public InventoryItem? GetById(string id) => _items.TryGetValue(id, out var item) ? item : null;

    public InventoryItem Add(InventoryItemRequest request)
    {
        var item = new InventoryItem
        {
            Id = Interlocked.Increment(ref _nextId).ToString(),
            Name = request.Name.Trim(),
            Sku = request.Sku.Trim(),
            Category = request.Category.Trim(),
            Quantity = request.Quantity,
            Price = request.Price,
            UpdatedAt = DateTime.UtcNow
        };

        _items[item.Id] = item;
        Persist();
        return item;
    }

    public InventoryItem? Update(string id, InventoryItemRequest request)
    {
        if (!_items.TryGetValue(id, out var existing))
        {
            return null;
        }

        existing.Name = request.Name.Trim();
        existing.Sku = request.Sku.Trim();
        existing.Category = request.Category.Trim();
        existing.Quantity = request.Quantity;
        existing.Price = request.Price;
        existing.UpdatedAt = DateTime.UtcNow;

        _items[id] = existing;
        Persist();
        return existing;
    }

    public bool Delete(string id)
    {
        var removed = _items.TryRemove(id, out _);
        if (removed)
        {
            Persist();
        }
        return removed;
    }
}
