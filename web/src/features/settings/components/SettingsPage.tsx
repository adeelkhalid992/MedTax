import { useEffect, useState } from "react";
import { changePassword } from "@/features/auth/api";
import { isTenantAdmin } from "@/lib/api";
import {
  fetchFbrSettings,
  saveFbrEnvironment,
  saveFbrProductionToken,
  saveFbrSandboxToken,
} from "../api";

type SettingsPageProps = {
  focus?: "fbr" | null;
  onFocusConsumed?: () => void;
};

export function SettingsPage({ focus = null, onFocusConsumed }: SettingsPageProps = {}) {
  const admin = isTenantAdmin();
  const [useSandbox, setUseSandbox] = useState(true);
  const [sandboxReady, setSandboxReady] = useState(false);
  const [productionReady, setProductionReady] = useState(false);
  const [sandboxToken, setSandboxToken] = useState("");
  const [productionToken, setProductionToken] = useState("");
  const defaultExpiry = () => {
    const d = new Date();
    d.setFullYear(d.getFullYear() + 5);
    return d.toISOString().slice(0, 10);
  };
  const [sandboxExpires, setSandboxExpires] = useState(defaultExpiry);
  const [productionExpires, setProductionExpires] = useState(defaultExpiry);
  const [busy, setBusy] = useState<"sandbox" | "production" | "env" | "password" | null>(null);
  const [currentPassword, setCurrentPassword] = useState("");
  const [newPassword, setNewPassword] = useState("");
  const [error, setError] = useState("");
  const [saved, setSaved] = useState("");

  function reload() {
    return fetchFbrSettings()
      .then((s) => {
        setUseSandbox(s.useSandbox);
        setSandboxReady(s.sandboxTokenReady);
        setProductionReady(s.productionTokenReady);
        if (s.sandboxTokenExpiresAt) setSandboxExpires(s.sandboxTokenExpiresAt.slice(0, 10));
        if (s.productionTokenExpiresAt) setProductionExpires(s.productionTokenExpiresAt.slice(0, 10));
      })
      .catch(() => setError("Could not load FBR settings"));
  }

  useEffect(() => {
    if (admin) void reload();
  }, [admin]);

  useEffect(() => {
    if (!admin || focus !== "fbr") return;
    window.setTimeout(() => {
      document.getElementById("fbr-credentials")?.scrollIntoView({ behavior: "smooth", block: "start" });
      onFocusConsumed?.();
    }, 150);
  }, [admin, focus, onFocusConsumed]);

  async function onSaveSandbox(e: React.FormEvent) {
    e.preventDefault();
    setError("");
    setSaved("");
    if (!sandboxToken.trim()) {
      setError("Paste your PRAL sandbox bearer token");
      return;
    }
    setBusy("sandbox");
    try {
      await saveFbrSandboxToken(sandboxToken.trim(), sandboxExpires || undefined);
      setSandboxToken("");
      setSandboxReady(true);
      setSaved("Sandbox token saved.");
    } catch {
      setError("Could not save sandbox token");
    } finally {
      setBusy(null);
    }
  }

  async function onSaveProduction(e: React.FormEvent) {
    e.preventDefault();
    setError("");
    setSaved("");
    if (!productionToken.trim()) {
      setError("Paste your PRAL production bearer token");
      return;
    }
    setBusy("production");
    try {
      await saveFbrProductionToken(productionToken.trim(), productionExpires || undefined);
      setProductionToken("");
      setProductionReady(true);
      setSaved("Production token saved.");
    } catch {
      setError("Could not save production token");
    } finally {
      setBusy(null);
    }
  }

  async function onToggleEnvironment(nextSandbox: boolean) {
    if (!nextSandbox && !window.confirm("Switch tenant to PRAL production? Live FBR posts will use the production URL.")) {
      return;
    }
    setError("");
    setSaved("");
    setBusy("env");
    try {
      await saveFbrEnvironment(nextSandbox);
      setUseSandbox(nextSandbox);
      setSaved(nextSandbox ? "Using sandbox environment." : "Using production environment.");
    } catch {
      setError("Could not update FBR environment");
    } finally {
      setBusy(null);
    }
  }

  const activeReady = useSandbox ? sandboxReady : productionReady;

  async function onChangePassword(e: React.FormEvent) {
    e.preventDefault();
    setError("");
    setSaved("");
    if (newPassword.length < 8) {
      setError("New password must be at least 8 characters");
      return;
    }
    setBusy("password");
    try {
      await changePassword(currentPassword, newPassword);
      setCurrentPassword("");
      setNewPassword("");
      setSaved("Password updated. Use the new password on next sign-in.");
    } catch {
      setError("Could not change password (check current password)");
    } finally {
      setBusy(null);
    }
  }

  return (
    <div style={{ display: "grid", gap: 20, maxWidth: 560 }}>
      <header>
        <h2 style={{ margin: 0 }}>Settings</h2>
        <p style={{ margin: "6px 0 0", color: "#666", fontSize: 14 }}>
          {admin
            ? "Tenant FBR credentials (encrypted at rest). Workers read the active environment when posting to PRAL."
            : "Account settings. FBR tokens are managed by tenant administrators."}
        </p>
      </header>

      <form
        onSubmit={onChangePassword}
        style={{ display: "grid", gap: 10, padding: 16, border: "1px solid #e0e0e0", borderRadius: 8 }}
      >
        <h3 style={{ margin: 0, fontSize: 16 }}>Account password</h3>
        <input
          type="password"
          autoComplete="current-password"
          placeholder="Current password"
          value={currentPassword}
          onChange={(e) => setCurrentPassword(e.target.value)}
        />
        <input
          type="password"
          autoComplete="new-password"
          placeholder="New password (min 8 characters)"
          value={newPassword}
          onChange={(e) => setNewPassword(e.target.value)}
        />
        <button type="submit" disabled={busy !== null}>
          {busy === "password" ? "Updating…" : "Change password"}
        </button>
      </form>

      {admin && (
      <>
      <section
        id="fbr-credentials"
        style={{ padding: 16, border: "1px solid #e0e0e0", borderRadius: 8, background: "#fafafa" }}
      >
        <h3 style={{ margin: "0 0 8px", fontSize: 16 }}>Active FBR environment</h3>
        <div style={{ display: "flex", gap: 8, alignItems: "center", flexWrap: "wrap" }}>
          <button
            type="button"
            disabled={busy === "env" || useSandbox}
            onClick={() => void onToggleEnvironment(true)}
          >
            Sandbox
          </button>
          <button
            type="button"
            disabled={busy === "env" || !useSandbox}
            onClick={() => void onToggleEnvironment(false)}
          >
            Production
          </button>
          <span style={{ fontSize: 14 }}>
            Active token:{" "}
            <strong style={{ color: activeReady ? "#2a7" : "#c60" }}>
              {activeReady ? "Ready" : "Not configured"}
            </strong>
          </span>
        </div>
      </section>

      <form onSubmit={onSaveSandbox} style={{ display: "grid", gap: 10 }}>
        <h3 style={{ margin: 0, fontSize: 16 }}>Sandbox bearer token</h3>
        <p style={{ margin: 0, fontSize: 12, color: "#666" }}>
          Optional host fallback: <code>FBR_SANDBOX_TOKEN</code>
        </p>
        <label style={{ display: "grid", gap: 4, fontSize: 14 }}>
          New sandbox token
          <input
            type="password"
            autoComplete="off"
            value={sandboxToken}
            onChange={(e) => setSandboxToken(e.target.value)}
            placeholder="Sandbox token from FBR"
            style={{ padding: 8 }}
          />
        </label>
        <label style={{ display: "grid", gap: 4, fontSize: 14 }}>
          Token expires (UTC date, from FBR letter)
          <input type="date" value={sandboxExpires} onChange={(e) => setSandboxExpires(e.target.value)} />
        </label>
        <button type="submit" disabled={busy !== null}>
          {busy === "sandbox" ? "Saving…" : "Save sandbox token"}
        </button>
      </form>

      <form onSubmit={onSaveProduction} style={{ display: "grid", gap: 10 }}>
        <h3 style={{ margin: 0, fontSize: 16 }}>Production bearer token</h3>
        <label style={{ display: "grid", gap: 4, fontSize: 14 }}>
          New production token
          <input
            type="password"
            autoComplete="off"
            value={productionToken}
            onChange={(e) => setProductionToken(e.target.value)}
            placeholder="Production token from FBR"
            style={{ padding: 8 }}
          />
        </label>
        <label style={{ display: "grid", gap: 4, fontSize: 14 }}>
          Token expires (UTC date)
          <input type="date" value={productionExpires} onChange={(e) => setProductionExpires(e.target.value)} />
        </label>
        <button type="submit" disabled={busy !== null}>
          {busy === "production" ? "Saving…" : "Save production token"}
        </button>
      </form>
      </>
      )}

      {saved && (
        <p style={{ margin: 0, color: "#2a7" }}>
          {saved}
          {admin ? " Run MedTax.Workers for queued FBR posts." : ""}
        </p>
      )}
      {error && <p style={{ margin: 0, color: "crimson" }}>{error}</p>}
    </div>
  );
}