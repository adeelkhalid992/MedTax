import { useEffect, useState } from "react";
import { FIELD_LIMITS } from "@/lib/validation/fieldLimits";
import { createTenantUser, fetchTenantUsers, updateTenantUser, type TenantUserAccount } from "../api";

export function UsersAdminPage() {
  const [users, setUsers] = useState<TenantUserAccount[]>([]);
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [createRole, setCreateRole] = useState<"Admin" | "BillingClerk">("BillingClerk");
  const [resetPassword, setResetPassword] = useState("");
  const [editingId, setEditingId] = useState<string | null>(null);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  function reload() {
    void fetchTenantUsers(true).then(setUsers).catch(() => setError("Could not load users"));
  }

  useEffect(() => {
    reload();
  }, []);

  async function onCreate(e: React.FormEvent) {
    e.preventDefault();
    setError("");
    const name = username.trim();
    if (name.length < FIELD_LIMITS.tenantUsernameMin || name.length > FIELD_LIMITS.tenantUsernameMax) {
      setError(`Username must be ${FIELD_LIMITS.tenantUsernameMin}–${FIELD_LIMITS.tenantUsernameMax} characters`);
      return;
    }
    if (password.length < 8) {
      setError("Password must be at least 8 characters");
      return;
    }
    setBusy(true);
    try {
      await createTenantUser(name, password, createRole);
      setUsername("");
      setPassword("");
      reload();
    } catch {
      setError("Could not create user (duplicate username?)");
    } finally {
      setBusy(false);
    }
  }

  function startEdit(user: TenantUserAccount) {
    setEditingId(user.id);
    setResetPassword("");
    setError("");
  }

  async function onSaveEdit(e: React.FormEvent) {
    e.preventDefault();
    if (!editingId) return;
    const row = users.find((u) => u.id === editingId);
    if (!row) return;
    setError("");
    if (resetPassword.length > 0 && resetPassword.length < 8) {
      setError("New password must be at least 8 characters");
      return;
    }
    setBusy(true);
    try {
      await updateTenantUser(editingId, {
        role: row.role,
        isActive: row.isActive,
        newPassword: resetPassword.length > 0 ? resetPassword : undefined,
      });
      setEditingId(null);
      setResetPassword("");
      reload();
    } catch {
      setError("Could not update user");
    } finally {
      setBusy(false);
    }
  }

  async function toggleActive(user: TenantUserAccount) {
    setError("");
    setBusy(true);
    try {
      await updateTenantUser(user.id, { role: user.role, isActive: !user.isActive });
      reload();
    } catch {
      setError(user.isActive ? "Could not deactivate (cannot deactivate yourself?)" : "Could not reactivate user");
    } finally {
      setBusy(false);
    }
  }

  return (
    <div style={{ display: "grid", gap: 20 }}>
      <header>
        <h2 style={{ margin: 0 }}>Tenant users</h2>
        <p style={{ margin: "6px 0 0", color: "#666", fontSize: 14 }}>
          Admin accounts for this hospital tenant. New users inherit your current outlet as their default login outlet.
        </p>
      </header>

      <form onSubmit={onCreate} style={{ display: "grid", gap: 10, maxWidth: 400 }}>
        <h3 style={{ margin: 0, fontSize: 16 }}>Add user</h3>
        <input
          value={username}
          onChange={(e) => setUsername(e.target.value)}
          placeholder="Username"
          autoComplete="off"
        />
        <input
          type="password"
          value={password}
          onChange={(e) => setPassword(e.target.value)}
          placeholder="Temporary password (min 8)"
          autoComplete="new-password"
        />
        <label style={{ display: "grid", gap: 4, fontSize: 14 }}>
          Role
          <select value={createRole} onChange={(e) => setCreateRole(e.target.value as "Admin" | "BillingClerk")}>
            <option value="BillingClerk">Billing clerk — patients, billing, reports</option>
            <option value="Admin">Admin — full tenant access</option>
          </select>
        </label>
        <button type="submit" disabled={busy}>
          {busy ? "Saving…" : "Create user"}
        </button>
      </form>

      {editingId && (
        <form onSubmit={onSaveEdit} style={{ display: "grid", gap: 10, maxWidth: 400, padding: 12, border: "1px solid #ddd", borderRadius: 8 }}>
          <h3 style={{ margin: 0, fontSize: 16 }}>Reset password</h3>
          <input
            type="password"
            value={resetPassword}
            onChange={(e) => setResetPassword(e.target.value)}
            placeholder="New password (optional)"
            autoComplete="new-password"
          />
          <div style={{ display: "flex", gap: 8 }}>
            <button type="submit" disabled={busy}>
              Save password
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
            <th align="left">Username</th>
            <th align="left">Role</th>
            <th align="left">Status</th>
            <th align="left">Actions</th>
          </tr>
        </thead>
        <tbody>
          {users.map((u) => (
            <tr key={u.id}>
              <td>{u.username}</td>
              <td>{u.role}</td>
              <td>{u.isActive ? "Active" : "Inactive"}</td>
              <td style={{ display: "flex", gap: 8, flexWrap: "wrap" }}>
                <button type="button" disabled={busy} onClick={() => startEdit(u)}>
                  Reset password
                </button>
                <button type="button" disabled={busy} onClick={() => void toggleActive(u)}>
                  {u.isActive ? "Deactivate" : "Activate"}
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