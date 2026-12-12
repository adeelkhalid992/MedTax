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
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { FIELD_LIMITS } from "@/lib/validation/fieldLimits";
import {
  createOutlet,
  fetchTenantOutletsAdmin,
  updateOutlet,
  type TenantOutletAdmin,
} from "../api";

export function OutletsAdminPage() {
  const addTriggerRef = useRef<HTMLButtonElement>(null);
  const [items, setItems] = useState<TenantOutletAdmin[]>([]);
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editingId, setEditingId] = useState<string | null>(null);
  const [name, setName] = useState("");
  const [isActive, setIsActive] = useState(true);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  function reload() {
    void fetchTenantOutletsAdmin().then(setItems).catch(() => setError("Could not load outlets"));
  }

  useEffect(() => {
    reload();
  }, []);

  function openCreate() {
    setEditingId(null);
    setName("");
    setIsActive(true);
    setError("");
    setDialogOpen(true);
  }

  function startEdit(item: TenantOutletAdmin) {
    setEditingId(item.id);
    setName(item.name);
    setIsActive(item.isActive);
    setError("");
    setDialogOpen(true);
  }

  function closeDialog() {
    setDialogOpen(false);
    setEditingId(null);
    window.requestAnimationFrame(() => addTriggerRef.current?.focus());
  }

  async function onSubmit(e: React.FormEvent) {
    e.preventDefault();
    setError("");
    const trimmed = name.trim();
    if (trimmed.length < FIELD_LIMITS.outletNameMin || trimmed.length > FIELD_LIMITS.outletNameMax) {
      setError(`Outlet name must be ${FIELD_LIMITS.outletNameMin}–${FIELD_LIMITS.outletNameMax} characters`);
      return;
    }
    setBusy(true);
    try {
      if (editingId) {
        await updateOutlet(editingId, { name: trimmed, isActive });
      } else {
        await createOutlet(trimmed);
      }
      closeDialog();
      reload();
    } catch {
      setError(
        editingId ? "Could not update outlet (last active branch or duplicate name?)" : "Could not create outlet (duplicate name?)",
      );
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="mx-auto grid max-w-3xl gap-6">
      <PageHeader
        title="Outlets / branches"
        description="Billings tag the selected outlet. Deactivate instead of delete to hide from billing clerks."
        primaryAction={
          <Button ref={addTriggerRef} type="button" onClick={openCreate}>
            Add outlet
          </Button>
        }
      />

      <Table>
        <TableHeader>
          <TableRow>
            <TableHead>Name</TableHead>
            <TableHead>Status</TableHead>
            <TableHead className="text-right">Actions</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {items.map((o) => (
            <TableRow key={o.id}>
              <TableCell>{o.name}</TableCell>
              <TableCell>{o.isActive ? "Active" : "Inactive"}</TableCell>
              <TableCell className="text-right">
                <Button type="button" size="sm" variant="outline" onClick={() => startEdit(o)}>
                  Edit
                </Button>
              </TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>

      <Dialog open={dialogOpen} onOpenChange={(o) => !o && closeDialog()}>
        <DialogContent className="sm:max-w-md">
          <DialogHeader>
            <DialogTitle>{editingId ? "Edit outlet" : "Add outlet"}</DialogTitle>
          </DialogHeader>
          <form onSubmit={onSubmit} className="grid gap-4">
            <div className="grid gap-2">
              <Label htmlFor="outlet-name">Branch name</Label>
              <Input id="outlet-name" value={name} onChange={(e) => setName(e.target.value)} required />
            </div>
            {editingId ? (
              <label className="flex cursor-pointer items-center gap-2 text-sm">
                <input
                  type="checkbox"
                  className="size-4 rounded border-input"
                  checked={isActive}
                  onChange={(e) => setIsActive(e.target.checked)}
                />
                Active (shown on billing)
              </label>
            ) : null}
            {error ? <p className="text-sm text-destructive">{error}</p> : null}
            <DialogFooter className="px-0 pb-0">
              <Button type="button" variant="outline" onClick={closeDialog}>
                Cancel
              </Button>
              <Button type="submit" disabled={busy}>
                {busy ? "Saving…" : editingId ? "Save" : "Create outlet"}
              </Button>
            </DialogFooter>
          </form>
        </DialogContent>
      </Dialog>

      {error && !dialogOpen ? <p className="text-sm text-destructive">{error}</p> : null}
    </div>
  );
}