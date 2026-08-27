# InventoryHub

A full-stack inventory management app built as a capstone project combining
front-end/back-end integration, JSON API design, debugging, and performance
optimization — all developed with **Microsoft Copilot** assisting at each step.

- **Back end:** ASP.NET Core 8 Web API (C#)
- **Front end:** Vanilla JavaScript (ES modules), HTML, CSS — no build step required
- **Data:** In-memory store backed by a JSON file on disk (swappable for a real database)

The API and front end are served from the **same ASP.NET Core process**, so there
are no CORS issues in normal use — open one URL and the whole app works.

## Features

- Browse inventory with search, category filtering, column sorting, and pagination
- Add, edit, and delete items through a modal form with client- and server-side validation
- Consistent `{ success, data, error, meta }` JSON envelope on every endpoint
- Centralized error handling middleware (404s, validation errors, and 500s all return the same shape)
- In-memory response caching with automatic invalidation on writes
- Gzip/Brotli response compression
- Basic rate limiting to protect the API from runaway clients
- Low-stock visual indicator, debounced search, and request-cancellation on the front end

## Project structure

```
InventoryHub/
├── Controllers/
│   └── InventoryController.cs      # REST endpoints
├── Services/
│   ├── IInventoryService.cs
│   └── InventoryService.cs         # business logic, validation, caching
├── Data/
│   ├── InventoryStore.cs           # thread-safe in-memory store + JSON persistence
│   └── inventory.seed.json         # seed data (copied to inventory.runtime.json on first run)
├── Models/
│   ├── InventoryItem.cs
│   ├── ApiResponse.cs              # shared JSON envelope + PageMeta
│   └── InventoryQuery.cs
├── Middleware/
│   └── ErrorHandlingMiddleware.cs  # global exception -> JSON error mapping
├── wwwroot/                        # front end (served statically)
│   ├── index.html
│   ├── styles.css
│   ├── api.js                      # fetch wrapper / API client
│   └── app.js                      # UI state, rendering, event handling
├── Program.cs                      # app startup + middleware pipeline
├── appsettings.json
└── InventoryHub.csproj
```

## Getting started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### Run it

```bash
git clone <your-repo-url>
cd InventoryHub
dotnet restore
dotnet run
```

Then open the URL printed in the console (e.g. `http://localhost:5080`) in your browser.
The API is available under `/api/inventory` on the same host and port.

> Note: this repo ships with a `NuGet.Config` that clears package sources, because the
> project intentionally uses **zero external NuGet packages** — everything (compression,
> rate limiting, caching, MVC) comes from the ASP.NET Core shared framework. If you add a
> package later, remove or adjust `NuGet.Config` first.

## API reference

All responses use the same envelope:

```json
{
  "success": true,
  "data": { /* payload, or null on error */ },
  "error": null,
  "meta": null
}
```

On failure:

```json
{
  "success": false,
  "data": null,
  "error": { "code": "VALIDATION_ERROR", "message": "One or more fields are invalid.", "details": { "name": "Name is required." } },
  "meta": null
}
```

| Method | Endpoint | Description |
|---|---|---|
| GET | `/api/inventory` | List items. Query params: `search`, `category`, `sortBy` (`name`\|`quantity`\|`price`\|`updatedAt`), `sortDir` (`asc`\|`desc`), `page`, `pageSize`. Returns `meta: { page, pageSize, totalItems, totalPages }`. |
| GET | `/api/inventory/categories` | Distinct list of categories currently in use. |
| GET | `/api/inventory/{id}` | Fetch a single item. 404 if not found. |
| POST | `/api/inventory` | Create an item. Body: `{ name, sku, category, quantity, price }`. 400 with field errors if invalid. |
| PUT | `/api/inventory/{id}` | Update an item. Same body shape as POST. |
| DELETE | `/api/inventory/{id}` | Delete an item. |

### Example

```bash
curl -X POST http://localhost:5080/api/inventory \
  -H "Content-Type: application/json" \
  -d '{"name":"USB-C Hub","sku":"UH-7007","category":"Electronics","quantity":25,"price":34.99}'
```

## Performance notes

- **Response caching:** `InventoryService` caches computed list pages in `IMemoryCache`
  for a short TTL (default 10s, configurable via `Cache:TtlMs`). The cache key includes
  a version number bumped on every write, so mutations are reflected immediately without
  manual cache-key tracking.
- **Compression:** Brotli/Gzip response compression is enabled for JSON and static assets.
- **Payload size:** List results are paginated server-side (`pageSize` capped at 100) so
  the client never has to download the full inventory to render one page.
- **Front end:** search input is debounced (300ms) and in-flight list requests are
  cancelled with `AbortController` when superseded, avoiding wasted requests and
  out-of-order UI updates.

## Reflection

See [`REFLECTION.md`](./REFLECTION.md) for a written summary of how Microsoft Copilot
was used at each stage of the project (integration, debugging, JSON design, and
performance optimization).
