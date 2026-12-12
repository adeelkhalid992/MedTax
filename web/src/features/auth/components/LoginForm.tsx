import { useState } from "react";
import { login } from "../api";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { ThemeToggle } from "@/components/ThemeToggle";

export function LoginForm({ onLoggedIn }: { onLoggedIn: () => void }) {
  const [tenantSlug, setTenantSlug] = useState(() => (import.meta.env.DEV ? "demo-medical" : ""));
  const [user, setUser] = useState(() => (import.meta.env.DEV ? "admin" : ""));
  const [pass, setPass] = useState(() => (import.meta.env.DEV ? "admin" : ""));
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  async function onSubmit(e: React.FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError("");
    try {
      await login(user, pass, tenantSlug);
      onLoggedIn();
    } catch {
      setError("Login failed");
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="relative flex min-h-svh items-center justify-center bg-muted/40 p-4">
      <div className="absolute top-4 right-4">
        <ThemeToggle showLabel={false} />
      </div>
      <Card className="w-full max-w-sm">
        <CardHeader className="text-center">
          <CardTitle className="text-2xl text-primary">MedTax</CardTitle>
          <CardDescription>Sign In to Your Medical Tax Workspace</CardDescription>
        </CardHeader>
        <CardContent>
          <form onSubmit={onSubmit} className="space-y-4">
            <div className="space-y-2">
              <Label htmlFor="tenant">Tenant slug</Label>
              <Input
                id="tenant"
                value={tenantSlug}
                onChange={(e) => setTenantSlug(e.target.value)}
                placeholder="demo-medical"
                autoComplete="organization"
              />
            </div>
            <div className="space-y-2">
              <Label htmlFor="username">Username</Label>
              <Input id="username" value={user} onChange={(e) => setUser(e.target.value)} autoComplete="username" />
            </div>
            <div className="space-y-2">
              <Label htmlFor="password">Password</Label>
              <Input
                id="password"
                type="password"
                value={pass}
                onChange={(e) => setPass(e.target.value)}
                autoComplete="current-password"
              />
            </div>
            {error ? (
              <Alert variant="destructive">
                <AlertDescription>{error}</AlertDescription>
              </Alert>
            ) : null}
            <Button type="submit" className="w-full" disabled={busy}>
              {busy ? "Signing in…" : "Sign in"}
            </Button>
          </form>
        </CardContent>
        {import.meta.env.DEV ? (
          <CardFooter className="justify-center">
            <p className="text-xs text-muted-foreground">Dev default: admin / admin</p>
          </CardFooter>
        ) : null}
      </Card>
    </div>
  );
}