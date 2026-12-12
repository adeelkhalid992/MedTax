import { useEffect, useRef, useState } from "react";
import { PageHeader } from "@/components/PageHeader";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { FIELD_LIMITS } from "@/lib/validation/fieldLimits";
import { createTenantUser, fetchTenantUsers, updateTenantUser, type TenantUserAccount } from "../api";

type UserDialogMode = "create" | "reset-password" | null;

export function UsersAdminPage() {
  const addTriggerRef = useRef<HTMLButtonElement>(null);
  const [users, setUsers] = useState<TenantUserAccount[]>([]);
  const [dialogMode, setDialogMode] = useState<UserDialogMode>(null);
  const [editingUser, setEditingUser] = useState<TenantUserAccount | null>(null);
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [createRole, setCreateRole] = useState<"Admin" | "BillingClerk">("BillingClerk");
  const [resetPassword, setResetPassword] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  function reload() {
    void fetchTenantUsers(true).then(setUsers).catch(() => setError("Could not load users"));
  }

  useEffect(() => {
    reload();
  }, []);

  function openCreate() {
    setDialogMode("create");
    setEditingUser(null);
    setUsername("");
    setPassword("");
    setCreateRole("BillingClerk");
    setError("");
  }

  function openResetPassword(user: TenantUserAccount) {
    setDialogMode("reset-password");
    setEditingUser(user);
    setResetPassword("");
    setError("");
  }

  function closeDialog() {
    setDialogMode(null);
    setEditingUser(null);
    window.requestAnimationFrame(() => addTriggerRef.current?.focus());
  }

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
      closeDialog();
      reload();
    } catch {
      setError("Could not create user (duplicate username?)");
    } finally {
      setBusy(false);
    }
  }

  async function onSavePassword(e: React.FormEvent) {
    e.preventDefault();
    if (!editingUser) return;
    setError("");
    if (resetPassword.length > 0 && resetPassword.length < 8) {
      setError("New password must be at least 8 characters");
      return;
    }
    if (resetPassword.length === 0) {
      setError("Enter a new password");
      return;
    }
    setBusy(true);
    try {
      await updateTenantUser(editingUser.id, {
        role: editingUser.role,
        isActive: editingUser.isActive,
        newPassword: resetPassword,
      });
      closeDialog();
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
    <div className="mx-auto grid max-w-4xl gap-6">
      <PageHeader
        title="Tenant users"
        description="Admin accounts for this hospital tenant. New users inherit your current outlet as their default login outlet."
        primaryAction={
          <Button ref={addTriggerRef} type="button" onClick={openCreate}>
            Add user
          </Button>
        }
      />

      <Table>
        <TableHeader>
          <TableRow>
            <TableHead>Username</TableHead>
            <TableHead>Role</TableHead>
            <TableHead>Status</TableHead>
            <TableHead className="text-right">Actions</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {users.map((u) => (
            <TableRow key={u.id}>
              <TableCell>{u.username}</TableCell>
              <TableCell>{u.role}</TableCell>
              <TableCell>{u.isActive ? "Active" : "Inactive"}</TableCell>
              <TableCell className="text-right">
                <div className="flex justify-end gap-1">
                  <Button type="button" size="sm" variant="outline" disabled={busy} onClick={() => openResetPassword(u)}>
                    Reset password
                  </Button>
                  <Button type="button" size="sm" variant="ghost" disabled={busy} onClick={() => void toggleActive(u)}>
                    {u.isActive ? "Deactivate" : "Activate"}
                  </Button>
                </div>
              </TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>

      <Dialog open={dialogMode !== null} onOpenChange={(o) => !o && closeDialog()}>
        <DialogContent className="sm:max-w-md">
          <DialogHeader>
            <DialogTitle>{dialogMode === "create" ? "Add user" : "Reset password"}</DialogTitle>
          </DialogHeader>
          {dialogMode === "create" ? (
            <form onSubmit={onCreate} className="grid gap-4">
              <div className="grid gap-2">
                <Label htmlFor="user-name">Username</Label>
                <Input
                  id="user-name"
                  value={username}
                  onChange={(e) => setUsername(e.target.value)}
                  autoComplete="off"
                  required
                />
              </div>
              <div className="grid gap-2">
                <Label htmlFor="user-pass">Temporary password</Label>
                <Input
                  id="user-pass"
                  type="password"
                  value={password}
                  onChange={(e) => setPassword(e.target.value)}
                  autoComplete="new-password"
                  required
                />
              </div>
              <div className="grid gap-2">
                <Label>Role</Label>
                <Select value={createRole} onValueChange={(v) => setCreateRole(v as "Admin" | "BillingClerk")}>
                  <SelectTrigger>
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="BillingClerk">Billing clerk — Patients, Billing, Reports</SelectItem>
                    <SelectItem value="Admin">Admin — Full tenant access</SelectItem>
                  </SelectContent>
                </Select>
              </div>
              {error ? <p className="text-sm text-destructive">{error}</p> : null}
              <DialogFooter className="px-0 pb-0">
                <Button type="button" variant="outline" onClick={closeDialog}>
                  Cancel
                </Button>
                <Button type="submit" disabled={busy}>
                  {busy ? "Saving…" : "Create user"}
                </Button>
              </DialogFooter>
            </form>
          ) : (
            <form onSubmit={onSavePassword} className="grid gap-4">
              <p className="text-sm text-muted-foreground">User: {editingUser?.username}</p>
              <div className="grid gap-2">
                <Label htmlFor="reset-pass">New password</Label>
                <Input
                  id="reset-pass"
                  type="password"
                  value={resetPassword}
                  onChange={(e) => setResetPassword(e.target.value)}
                  autoComplete="new-password"
                  required
                />
              </div>
              {error ? <p className="text-sm text-destructive">{error}</p> : null}
              <DialogFooter className="px-0 pb-0">
                <Button type="button" variant="outline" onClick={closeDialog}>
                  Cancel
                </Button>
                <Button type="submit" disabled={busy}>
                  {busy ? "Saving…" : "Save password"}
                </Button>
              </DialogFooter>
            </form>
          )}
        </DialogContent>
      </Dialog>

      {error && dialogMode === null ? <p className="text-sm text-destructive">{error}</p> : null}
    </div>
  );
}