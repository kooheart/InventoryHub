using InventoryHub.Models;
using InventoryHub.Services;
using Microsoft.AspNetCore.Mvc;

namespace InventoryHub.Controllers;

[ApiController]
[Route("api/inventory")]
[Produces("application/json")]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _service;
    private readonly ILogger<InventoryController> _logger;

    public InventoryController(IInventoryService service, ILogger<InventoryController> logger)
    {
        _service = service;
        _logger = logger;
    }

    /// <summary>
    /// GET /api/inventory?search=&category=&sortBy=&sortDir=&page=&pageSize=
    /// Returns a page of inventory items. Supports search, category filter and sorting.
    /// </summary>
    [HttpGet]
    public ActionResult<ApiResponse<List<InventoryItem>>> GetItems([FromQuery] InventoryQuery query)
    {
        var (items, meta) = _service.GetItems(query);
        return Ok(ApiResponse<List<InventoryItem>>.Ok(items, meta));
    }

    /// <summary>GET /api/inventory/categories — distinct category list for filter dropdowns.</summary>
    [HttpGet("categories")]
    public ActionResult<ApiResponse<List<string>>> GetCategories()
    {
        return Ok(ApiResponse<List<string>>.Ok(_service.GetCategories()));
    }

    /// <summary>GET /api/inventory/{id}</summary>
    [HttpGet("{id}")]
    public ActionResult<ApiResponse<InventoryItem>> GetById(string id)
    {
        var item = _service.GetById(id); // throws NotFoundException -> handled centrally
        return Ok(ApiResponse<InventoryItem>.Ok(item));
    }

    /// <summary>POST /api/inventory — create a new item.</summary>
    [HttpPost]
    public ActionResult<ApiResponse<InventoryItem>> Create([FromBody] InventoryItemRequest request)
    {
        var created = _service.Create(request);
        _logger.LogInformation("Created inventory item {Id} ({Name})", created.Id, created.Name);
        return CreatedAtAction(nameof(GetById), new { id = created.Id },
            ApiResponse<InventoryItem>.Ok(created));
    }

    /// <summary>PUT /api/inventory/{id} — replace an existing item.</summary>
    [HttpPut("{id}")]
    public ActionResult<ApiResponse<InventoryItem>> Update(string id, [FromBody] InventoryItemRequest request)
    {
        var updated = _service.Update(id, request);
        return Ok(ApiResponse<InventoryItem>.Ok(updated));
    }

    /// <summary>DELETE /api/inventory/{id}</summary>
    [HttpDelete("{id}")]
    public IActionResult Delete(string id)
    {
        _service.Delete(id);
        return Ok(ApiResponse<object>.Ok(new { id }));
    }
}
