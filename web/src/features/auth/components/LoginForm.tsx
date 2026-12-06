import { useState } from "react";
import { login } from "../api";

export function LoginForm({ onLoggedIn }: { onLoggedIn: () => void }) {
  const [tenantSlug, setTenantSlug] = useState("demo-medical");
  const [user, setUser] = useState("admin");
  const [pass, setPass] = useState("admin");
  const [error, setError] = useState("");

  async function onSubmit(e: React.FormEvent) {
    e.preventDefault();
    try {
      await login(user, pass, tenantSlug);
      onLoggedIn();
    } catch {
      setError("Login failed");
    }
  }

  return (
    <form onSubmit={onSubmit} style={{ display: "grid", gap: 8, maxWidth: 320 }}>
      <h2>Sign in</h2>
      <input value={tenantSlug} onChange={(e) => setTenantSlug(e.target.value)} placeholder="Tenant slug" />
      <input value={user} onChange={(e) => setUser(e.target.value)} placeholder="Username" />
      <input type="password" value={pass} onChange={(e) => setPass(e.target.value)} placeholder="Password" />
      <button type="submit">Login</button>
      {error && <p style={{ color: "crimson" }}>{error}</p>}
      <p style={{ fontSize: 12, color: "#666" }}>Dev default: admin / admin</p>
    </form>
  );
}