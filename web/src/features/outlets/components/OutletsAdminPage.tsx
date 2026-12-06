import { useEffect, useState } from "react";
import { FIELD_LIMITS } from "@/lib/validation/fieldLimits";
import {
  createOutlet,
  fetchTenantOutletsAdmin,
  updateOutlet,
  type TenantOutletAdmin,
} from "../api";

export function OutletsAdminPage() {
  const [items, setItems] = useState<TenantOutletAdmin[]>([]);
  const [name, setName] = useState("");
  const [editingId, setEditingId] = useState<string | null>(null);
  const [editName, setEditName] = useState("");
  const [editActive, setEditActive] = useState(true);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  function reload() {
    void fetchTenantOutletsAdmin().then(setItems).catch(() => setError("Could not load outlets"));
  }

  useEffect(() => {
    reload();
  }, []);

  function startEdit(item: TenantOutletAdmin) {
    setEditingId(item.id);
    setEditName(item.name);
    setEditActive(item.isActive);
    setError("");
  }

  async function onCreate(e: React.FormEvent) {
    e.preventDefault();
    setError("");
    const trimmed = name.trim();
    if (trimmed.length < FIELD_LIMITS.outletNameMin || trimmed.length > FIELD_LIMITS.outletNameMax) {
      setError(`Outlet name must be ${FIELD_LIMITS.outletNameMin}–${FIELD_LIMITS.outletNameMax} characters`);
      return;
    }
    setBusy(true);
    try {
      await createOutlet(trimmed);
      setName("");
      reload();
    } catch {
      setError("Could not create outlet (duplicate name?)");
    } finally {
      setBusy(false);
    }
  }

  async function onSaveEdit(e: React.FormEvent) {
    e.preventDefault();
    if (!editingId) return;
    setError("");
    const trimmed = editName.trim();
    if (trimmed.length < FIELD_LIMITS.outletNameMin || trimmed.length > FIELD_LIMITS.outletNameMax) {
      setError(`Outlet name must be ${FIELD_LIMITS.outletNameMin}–${FIELD_LIMITS.outletNameMax} characters`);
      return;
    }
    setBusy(true);
    try {
      await updateOutlet(editingId, { name: trimmed, isActive: editActive });
      setEditingId(null);
      reload();
    } catch {
      setError("Could not update outlet (last active branch or duplicate name?)");
    } finally {
      setBusy(false);
    }
  }

  return (
    <div style={{ display: "grid", gap: 20 }}>
      <header>
        <h2 style={{ margin: 0 }}>Outlets / branches</h2>
        <p style={{ margin: "6px 0 0", color: "#666", fontSize: 14 }}>
          Billings tag the selected outlet. Deactivate instead of delete to hide from billing clerks.
        </p>
      </header>

      <form onSubmit={onCreate} style={{ display: "grid", gap: 10, maxWidth: 400 }}>
        <h3 style={{ margin: 0, fontSize: 16 }}>Add outlet</h3>
        <input value={name} onChange={(e) => setName(e.target.value)} placeholder="Branch name" />
        <button type="submit" disabled={busy}>
          {busy ? "Saving…" : "Create outlet"}
        </button>
      </form>

      {editingId && (
        <form onSubmit={onSaveEdit} style={{ display: "grid", gap: 10, maxWidth: 400, padding: 12, border: "1px solid #ddd", borderRadius: 8 }}>
          <h3 style={{ margin: 0, fontSize: 16 }}>Edit outlet</h3>
          <input value={editName} onChange={(e) => setEditName(e.target.value)} />
          <label style={{ display: "flex", gap: 8, alignItems: "center" }}>
            <input type="checkbox" checked={editActive} onChange={(e) => setEditActive(e.target.checked)} />
            Active (shown on billing)
          </label>
          <div style={{ display: "flex", gap: 8 }}>
            <button type="submit" disabled={busy}>
              Save
            </button>
            <button type="button" onClick={() => setEditingId(null)}>
              Cancel
            </button>
          </div>
        </form>
      )}

      <table style={{ width: "100%", borderCollapse: "collapse", fontSize: 14 }}>
        <thead>
          <tr>
            <th align="left">Name</th>
            <th align="left">Status</th>
            <th align="left">Actions</th>
          </tr>
        </thead>
        <tbody>
          {items.map((o) => (
            <tr key={o.id}>
              <td>{o.name}</td>
              <td>{o.isActive ? "Active" : "Inactive"}</td>
              <td>
                <button type="button" disabled={busy} onClick={() => startEdit(o)}>
                  Edit
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>

      {error && <p style={{ color: "crimson", margin: 0 }}>{error}</p>}
    </div>
  );
}