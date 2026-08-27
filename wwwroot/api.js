// api.js
// Thin wrapper around fetch() for talking to the InventoryHub API.
// Centralizes: base URL, JSON envelope unwrapping, error normalization,
// and request cancellation (so a fast-typing search doesn't pile up stale requests).

const BASE_URL = "/api/inventory";

export class ApiError extends Error {
  constructor(message, code, status, details) {
    super(message);
    this.code = code;
    this.status = status;
    this.details = details;
  }
}

/**
 * Performs a fetch against the API and unwraps the { success, data, error, meta }
 * envelope every endpoint returns, throwing a normalized ApiError on failure.
 */
async function request(path, options = {}) {
  const res = await fetch(`${BASE_URL}${path}`, {
    headers: { "Content-Type": "application/json" },
    ...options
  });

  // 204 No Content (not currently used, but handled defensively)
  if (res.status === 204) return { data: null, meta: null };

  let body;
  try {
    body = await res.json();
  } catch {
    throw new ApiError("The server returned an unreadable response.", "PARSE_ERROR", res.status);
  }

  if (!res.ok || body.success === false) {
    const err = body.error || {};
    throw new ApiError(
      err.message || "Something went wrong.",
      err.code || "UNKNOWN_ERROR",
      res.status,
      err.details
    );
  }

  return { data: body.data, meta: body.meta };
}

function buildQuery(params) {
  const usp = new URLSearchParams();
  Object.entries(params).forEach(([key, value]) => {
    if (value !== undefined && value !== null && value !== "") {
      usp.set(key, value);
    }
  });
  const qs = usp.toString();
  return qs ? `?${qs}` : "";
}

export const InventoryApi = {
  /**
   * @param {{search?:string, category?:string, sortBy?:string, sortDir?:string, page?:number, pageSize?:number}} params
   * @param {AbortSignal} [signal]
   */
  list(params = {}, signal) {
    return request(buildQuery(params), { signal });
  },

  get(id, signal) {
    return request(`/${encodeURIComponent(id)}`, { signal });
  },

  categories(signal) {
    return request("/categories", { signal });
  },

  create(payload) {
    return request("", { method: "POST", body: JSON.stringify(payload) });
  },

  update(id, payload) {
    return request(`/${encodeURIComponent(id)}`, { method: "PUT", body: JSON.stringify(payload) });
  },

  remove(id) {
    return request(`/${encodeURIComponent(id)}`, { method: "DELETE" });
  }
};
