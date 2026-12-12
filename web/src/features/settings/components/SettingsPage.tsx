import { useEffect, useState } from "react";
import { ConfirmDialog } from "@/components/ConfirmDialog";
import { changePassword } from "@/features/auth/api";
import { isTenantAdmin } from "@/lib/api";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { toast } from "sonner";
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
  const [prodConfirmOpen, setProdConfirmOpen] = useState(false);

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
    if (!nextSandbox) {
      setProdConfirmOpen(true);
      return;
    }
    await applyEnvironment(true);
  }

  async function applyEnvironment(nextSandbox: boolean) {
    setError("");
    setSaved("");
    setBusy("env");
    try {
      await saveFbrEnvironment(nextSandbox);
      setUseSandbox(nextSandbox);
      const msg = nextSandbox ? "Using sandbox environment." : "Using production environment.";
      setSaved(msg);
      toast.success(msg);
    } catch {
      setError("Could not update FBR environment");
      toast.error("Could not update FBR environment");
    } finally {
      setBusy(null);
      setProdConfirmOpen(false);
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
    <div className="mx-auto grid max-w-xl gap-6">
      <p className="text-sm text-muted-foreground">
        {admin
          ? "Tenant FBR credentials (encrypted at rest). Workers read the active environment when posting to PRAL."
          : "Account settings. FBR tokens are managed by tenant administrators."}
      </p>

      <Card>
        <CardHeader>
          <CardTitle>Account Password</CardTitle>
        </CardHeader>
        <CardContent>
          <form onSubmit={onChangePassword} className="grid gap-3">
            <Input
              type="password"
              autoComplete="current-password"
              placeholder="Current Password"
              value={currentPassword}
              onChange={(e) => setCurrentPassword(e.target.value)}
            />
            <Input
              type="password"
              autoComplete="new-password"
              placeholder="New Password (Min 8 Characters)"
              value={newPassword}
              onChange={(e) => setNewPassword(e.target.value)}
            />
            <Button type="submit" disabled={busy !== null}>
              {busy === "password" ? "Updating…" : "Change Password"}
            </Button>
          </form>
        </CardContent>
      </Card>

      {admin ? (
        <>
          <Card id="fbr-credentials" className="border-fbr-border bg-fbr/20">
            <CardHeader>
              <CardTitle className="text-fbr-foreground">Active FBR Environment</CardTitle>
            </CardHeader>
            <CardContent className="flex flex-wrap items-center gap-3">
              <Button type="button" variant={useSandbox ? "default" : "outline"} disabled={busy === "env"} onClick={() => void onToggleEnvironment(true)}>
                Sandbox
              </Button>
              <Button type="button" variant={!useSandbox ? "default" : "outline"} disabled={busy === "env"} onClick={() => void onToggleEnvironment(false)}>
                Production
              </Button>
              <span className="text-sm">
                Active token:{" "}
                <Badge variant={activeReady ? "success" : "warning"}>{activeReady ? "Ready" : "Not configured"}</Badge>
              </span>
            </CardContent>
          </Card>

          <Card>
            <CardHeader>
              <CardTitle>Sandbox Bearer Token</CardTitle>
              <CardDescription>
                Optional host fallback: <code>FBR_SANDBOX_TOKEN</code>
              </CardDescription>
            </CardHeader>
            <CardContent>
              <form onSubmit={onSaveSandbox} className="grid gap-3">
                <div className="space-y-1.5">
                  <Label htmlFor="sandbox-token">New sandbox token</Label>
                  <Input
                    id="sandbox-token"
                    type="password"
                    autoComplete="off"
                    value={sandboxToken}
                    onChange={(e) => setSandboxToken(e.target.value)}
                    placeholder="Sandbox Token From FBR"
                  />
                </div>
                <div className="space-y-1.5">
                  <Label htmlFor="sandbox-exp">Token expires (UTC)</Label>
                  <Input id="sandbox-exp" type="date" value={sandboxExpires} onChange={(e) => setSandboxExpires(e.target.value)} />
                </div>
                <Button type="submit" disabled={busy !== null}>
                  {busy === "sandbox" ? "Saving…" : "Save Sandbox Token"}
                </Button>
              </form>
            </CardContent>
          </Card>

          <Card>
            <CardHeader>
              <CardTitle>Production Bearer Token</CardTitle>
            </CardHeader>
            <CardContent>
              <form onSubmit={onSaveProduction} className="grid gap-3">
                <div className="space-y-1.5">
                  <Label htmlFor="prod-token">New production token</Label>
                  <Input
                    id="prod-token"
                    type="password"
                    autoComplete="off"
                    value={productionToken}
                    onChange={(e) => setProductionToken(e.target.value)}
                    placeholder="Production Token From FBR"
                  />
                </div>
                <div className="space-y-1.5">
                  <Label htmlFor="prod-exp">Token expires (UTC)</Label>
                  <Input id="prod-exp" type="date" value={productionExpires} onChange={(e) => setProductionExpires(e.target.value)} />
                </div>
                <Button type="submit" disabled={busy !== null}>
                  {busy === "production" ? "Saving…" : "Save Production Token"}
                </Button>
              </form>
            </CardContent>
          </Card>
        </>
      ) : null}

      {saved ? (
        <Alert className="border-success/30 bg-success/10">
          <AlertDescription>
            {saved}
            {admin ? " Run MedTax.Workers for queued FBR posts." : ""}
          </AlertDescription>
        </Alert>
      ) : null}
      {error ? (
        <Alert variant="destructive">
          <AlertDescription>{error}</AlertDescription>
        </Alert>
      ) : null}

      <ConfirmDialog
        open={prodConfirmOpen}
        onOpenChange={setProdConfirmOpen}
        title="Switch to PRAL production?"
        description="Live FBR posts will use the production URL. Confirm only when your production bearer token is saved."
        confirmLabel="Use Production"
        variant="destructive"
        onConfirm={() => void applyEnvironment(false)}
      />
    </div>
  );
}