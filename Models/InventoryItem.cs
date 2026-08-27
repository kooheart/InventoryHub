namespace InventoryHub.Models;

/// <summary>
/// Represents a single item tracked in the inventory.
/// </summary>
public class InventoryItem
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// Shape used for create/update requests coming from the front end.
/// Kept separate from InventoryItem so clients never have to send
/// server-owned fields like Id or UpdatedAt.
/// </summary>
public class InventoryItemRequest
{
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Price { get; set; }
}
