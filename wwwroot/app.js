// app.js
import { InventoryApi, ApiError } from "./api.js";

const state = {
  search: "",
  category: "",
  sortBy: "name",
  sortDir: "asc",
  page: 1,
  pageSize: 10,
  editingId: null
};

// Keeps track of the in-flight list request so a fast typist doesn't end up
// with an older response overwriting a newer one (classic race condition).
let activeListController = null;

const els = {
  searchInput: document.getElementById("searchInput"),
  categoryFilter: document.getElementById("categoryFilter"),
  sortBy: document.getElementById("sortBy"),
  sortDirBtn: document.getElementById("sortDirBtn"),
  addItemBtn: document.getElementById("addItemBtn"),
  statusBanner: document.getElementById("statusBanner"),
  tableBody: document.getElementById("inventoryBody"),
  pagination: document.getElementById("pagination"),
  dialog: document.getElementById("itemDialog"),
  dialogTitle: document.getElementById("dialogTitle"),
  form: document.getElementById("itemForm"),
  formError: document.getElementById("formError"),
  cancelBtn: document.getElementById("cancelBtn"),
  categoryOptions: document.getElementById("categoryOptions")
};

function debounce(fn, delayMs) {
  let timer;
  return (...args) => {
    clearTimeout(timer);
    timer = setTimeout(() => fn(...args), delayMs);
  };
}

function showBanner(message, type = "info") {
  els.statusBanner.textContent = message;
  els.statusBanner.className = `status-banner ${type}`;
  els.statusBanner.hidden = false;
}

function hideBanner() {
  els.statusBanner.hidden = true;
}

function formatMoney(value) {
  return new Intl.NumberFormat("en-US", { style: "currency", currency: "USD" }).format(value);
}

function formatDate(iso) {
  return new Date(iso).toLocaleDateString(undefined, { year: "numeric", month: "short", day: "numeric" });
}

async function loadCategories(selected = "") {
  try {
    const { data } = await InventoryApi.categories();
    const options = ['<option value="">All categories</option>', ...data.map((c) => `<option value="${c}">${c}</option>`)];
    els.categoryFilter.innerHTML = options.join("");
    els.categoryFilter.value = selected;
    els.categoryOptions.innerHTML = data.map((c) => `<option value="${c}"></option>`).join("");
  } catch (err) {
    // Non-fatal: filters just won't be populated.
    console.warn("Could not load categories", err);
  }
}

async function loadItems() {
  // Cancel any in-flight request before starting a new one.
  if (activeListController) activeListController.abort();
  activeListController = new AbortController();

  els.tableBody.innerHTML = `<tr><td colspan="7" class="loading-row">Loading inventory…</td></tr>`;

  try {
    const { data, meta } = await InventoryApi.list(
      {
        search: state.search,
        category: state.category,
        sortBy: state.sortBy,
        sortDir: state.sortDir,
        page: state.page,
        pageSize: state.pageSize
      },
      activeListController.signal
    );

    hideBanner();
    renderRows(data);
    renderPagination(meta);
  } catch (err) {
    if (err.name === "AbortError") return; // superseded by a newer request
    renderRows([]);
    renderPagination(null);
    const message = err instanceof ApiError ? err.message : "Could not reach the InventoryHub API.";
    showBanner(message, "error");
  }
}

function renderRows(items) {
  if (!items.length) {
    els.tableBody.innerHTML = `<tr><td colspan="7" class="empty-row">No items match your filters.</td></tr>`;
    return;
  }

  els.tableBody.innerHTML = items
    .map((item) => {
      const lowStock = item.quantity <= 10;
      return `
        <tr data-id="${item.id}">
          <td>${escapeHtml(item.name)}</td>
          <td>${escapeHtml(item.sku)}</td>
          <td>${escapeHtml(item.category)}</td>
          <td class="${lowStock ? "low-stock" : ""}">${item.quantity}${lowStock ? " ⚠" : ""}</td>
          <td>${formatMoney(item.price)}</td>
          <td>${formatDate(item.updatedAt)}</td>
          <td class="row-actions">
            <button class="edit" data-action="edit" data-id="${item.id}">Edit</button>
            <button class="delete" data-action="delete" data-id="${item.id}">Delete</button>
          </td>
        </tr>`;
    })
    .join("");
}

function renderPagination(meta) {
  if (!meta || meta.totalPages <= 1) {
    els.pagination.innerHTML = "";
    return;
  }

  const buttons = [];
  for (let p = 1; p <= meta.totalPages; p++) {
    buttons.push(
      `<button data-page="${p}" ${p === meta.page ? 'aria-current="page"' : ""}>${p}</button>`
    );
  }
  els.pagination.innerHTML = buttons.join("");
}

function escapeHtml(str) {
  const div = document.createElement("div");
  div.textContent = str ?? "";
  return div.innerHTML;
}

// ---- Event wiring --------------------------------------------------------

const debouncedSearch = debounce((value) => {
  state.search = value;
  state.page = 1;
  loadItems();
}, 300);

els.searchInput.addEventListener("input", (e) => debouncedSearch(e.target.value));

els.categoryFilter.addEventListener("change", (e) => {
  state.category = e.target.value;
  state.page = 1;
  loadItems();
});

els.sortBy.addEventListener("change", (e) => {
  state.sortBy = e.target.value;
  loadItems();
});

els.sortDirBtn.addEventListener("click", () => {
  state.sortDir = state.sortDir === "asc" ? "desc" : "asc";
  els.sortDirBtn.textContent = state.sortDir === "asc" ? "▲ Asc" : "▼ Desc";
  loadItems();
});

els.pagination.addEventListener("click", (e) => {
  const page = e.target?.dataset?.page;
  if (page) {
    state.page = Number(page);
    loadItems();
  }
});

els.tableBody.addEventListener("click", async (e) => {
  const action = e.target?.dataset?.action;
  const id = e.target?.dataset?.id;
  if (!action || !id) return;

  if (action === "edit") {
    openDialog(id);
  } else if (action === "delete") {
    if (!confirm("Delete this item? This cannot be undone.")) return;
    try {
      await InventoryApi.remove(id);
      showBanner("Item deleted.", "info");
      loadItems();
      loadCategories(state.category);
    } catch (err) {
      showBanner(err.message, "error");
    }
  }
});

els.addItemBtn.addEventListener("click", () => openDialog(null));
els.cancelBtn.addEventListener("click", () => els.dialog.close());

async function openDialog(id) {
  state.editingId = id;
  els.formError.hidden = true;
  els.form.reset();

  if (id) {
    els.dialogTitle.textContent = "Edit item";
    try {
      const { data } = await InventoryApi.get(id);
      els.form.name.value = data.name;
      els.form.sku.value = data.sku;
      els.form.category.value = data.category;
      els.form.quantity.value = data.quantity;
      els.form.price.value = data.price;
    } catch (err) {
      showBanner(err.message, "error");
      return;
    }
  } else {
    els.dialogTitle.textContent = "Add item";
  }

  els.dialog.showModal();
}

els.form.addEventListener("submit", async (e) => {
  e.preventDefault();
  els.formError.hidden = true;

  const payload = {
    name: els.form.name.value.trim(),
    sku: els.form.sku.value.trim(),
    category: els.form.category.value.trim(),
    quantity: Number(els.form.quantity.value),
    price: Number(els.form.price.value)
  };

  try {
    if (state.editingId) {
      await InventoryApi.update(state.editingId, payload);
      showBanner("Item updated.", "info");
    } else {
      await InventoryApi.create(payload);
      showBanner("Item created.", "info");
    }
    els.dialog.close();
    loadItems();
    loadCategories(state.category);
  } catch (err) {
    const detail = err.details ? Object.values(err.details).join(" ") : "";
    els.formError.textContent = `${err.message} ${detail}`.trim();
    els.formError.hidden = false;
  }
});

// ---- Init ------------------------------------------------------------

loadCategories();
loadItems();
