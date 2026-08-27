using InventoryHub.Models;

namespace InventoryHub.Services;

public class ValidationException : Exception
{
    public Dictionary<string, string> Errors { get; }

    public ValidationException(Dictionary<string, string> errors)
        : base("One or more fields are invalid.")
    {
        Errors = errors;
    }
}

public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}

public interface IInventoryService
{
    (List<InventoryItem> Items, PageMeta Meta) GetItems(InventoryQuery query);
    InventoryItem GetById(string id);
    InventoryItem Create(InventoryItemRequest request);
    InventoryItem Update(string id, InventoryItemRequest request);
    void Delete(string id);
    List<string> GetCategories();
}
