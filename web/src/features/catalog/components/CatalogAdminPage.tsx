import { useEffect, useState } from "react";
import { FIELD_LIMITS } from "@/lib/validation/fieldLimits";
import {
  createCatalogService,
  fetchCatalogServicesAdmin,
  updateCatalogService,
  type CatalogService,
} from "../api";

type FormState = {
  name: string;
  defaultRate: string;
  hsCode: string;
  lineType: string;
  sortOrder: string;
  isActive: boolean;
};

function emptyForm(): FormState {
  return { name: "", defaultRate: "", hsCode: "998314", lineType: "1", sortOrder: "50", isActive: true };
}

export function CatalogAdminPage() {
  const [items, setItems] = useState<CatalogService[]>([]);
  const [form, setForm] = useState<FormState>(emptyForm());
  const [editingId, setEditingId] = useState<string | null>(null);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  function reload() {
    void fetchCatalogServicesAdmin().then(setItems).catch(() => setError("Could not load catalog"));
  }

  useEffect(() => {
    reload();
  }, []);

  function startEdit(item: CatalogService) {
    setEditingId(item.id);
    setForm({
      name: item.name,
      defaultRate: String(item.defaultRate),
      hsCode: item.hsCode,
      lineType: String(item.lineType),
      sortOrder: String(item.sortOrder),
      isActive: item.isActive ?? true,
    });
    setError("");
  }

  function cancelEdit() {
    setEditingId(null);
    setForm(emptyForm());
  }

  async function onSubmit(e: React.FormEvent) {
    e.preventDefault();
    setError("");
    const rate = Number.parseFloat(form.defaultRate);
    if (!form.name.trim() || Number.isNaN(rate) || rate < 0 || rate > FIELD_LIMITS.maxFee) {
      setError("Check name and default rate");
      return;
    }
    const payload = {
      name: form.name.trim(),
      defaultRate: rate,
      hsCode: form.hsCode.trim() || "998314",
      lineType: Number.parseInt(form.lineType, 10) || 1,
      sortOrder: Number.parseInt(form.sortOrder, 10) || 0,
      isActive: form.isActive,
    };
    setBusy(true);
    try {
      if (editingId) {
        await updateCatalogService(editingId, payload);
      } else {
        await createCatalogService(payload);
      }
      cancelEdit();
      reload();
    } catch {
      setError(editingId ? "Could not update service" : "Could not create service");
    } finally {
      setBusy(false);
    }
  }

  return (
    <div style={{ display: "grid", gap: 20 }}>
      <header>
        <h2 style={{ margin: 0 }}>Service catalog</h2>
        <p style={{ margin: "6px 0 0", color: "#666", fontSize: 14 }}>
          Billings pick from active services. Deactivate instead of delete to hide from billing.
        </p>
      </header>

      <table style={{ width: "100%", borderCollapse: "collapse", fontSize: 14 }}>
        <thead>
          <tr>
            <th align="left">Name</th>
            <th align="right">Rate</th>
            <th align="left">HS</th>
            <th align="left">Active</th>
            <th align="left">Actions</th>
          </tr>
        </thead>
        <tbody>
          {items.map((item) => (
            <tr key={item.id} style={{ opacity: item.isActive ? 1 : 0.55 }}>
              <td>{item.name}</td>
              <td align="right">{item.defaultRate.toFixed(2)}</td>
              <td>{item.hsCode}</td>
              <td>{item.isActive ? "Yes" : "No"}</td>
              <td>
                <button type="button" onClick={() => startEdit(item)}>
                  Edit
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>

      <form onSubmit={onSubmit} style={{ display: "grid", gap: 10, maxWidth: 480, padding: 16, border: "1px solid #ddd", borderRadius: 8 }}>
        <h3 style={{ margin: 0 }}>{editingId ? "Edit service" : "Add service"}</h3>
        <input placeholder="Name" value={form.name} onChange={(e) => setForm((f) => ({ ...f, name: e.target.value }))} required />
        <input
          type="number"
          step="0.01"
          placeholder="Default rate"
          value={form.defaultRate}
          onChange={(e) => setForm((f) => ({ ...f, defaultRate: e.target.value }))}
          required
        />
        <input placeholder="HS code" value={form.hsCode} onChange={(e) => setForm((f) => ({ ...f, hsCode: e.target.value }))} />
        <div style={{ display: "flex", gap: 8 }}>
          <label>
            Line type
            <select value={form.lineType} onChange={(e) => setForm((f) => ({ ...f, lineType: e.target.value }))}>
              <option value="1">Service</option>
              <option value="2">Goods</option>
            </select>
          </label>
          <label>
            Sort
            <input
              type="number"
              style={{ width: 72 }}
              value={form.sortOrder}
              onChange={(e) => setForm((f) => ({ ...f, sortOrder: e.target.value }))}
            />
          </label>
        </div>
        <label style={{ display: "flex", gap: 8, alignItems: "center" }}>
          <input type="checkbox" checked={form.isActive} onChange={(e) => setForm((f) => ({ ...f, isActive: e.target.checked }))} />
          Active on billing picker
        </label>
        <div style={{ display: "flex", gap: 8 }}>
          <button type="submit" disabled={busy}>
            {busy ? "Saving…" : editingId ? "Save changes" : "Add service"}
          </button>
          {editingId && (
            <button type="button" onClick={cancelEdit}>
              Cancel
            </button>
          )}
        </div>
      </form>

      {error && <p style={{ color: "crimson" }}>{error}</p>}
    </div>
  );
}