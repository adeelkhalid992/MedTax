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
  const addTriggerRef = useRef<HTMLButtonElement>(null);
  const [items, setItems] = useState<CatalogService[]>([]);
  const [form, setForm] = useState<FormState>(emptyForm());
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editingId, setEditingId] = useState<string | null>(null);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  function reload() {
    void fetchCatalogServicesAdmin().then(setItems).catch(() => setError("Could not load catalog"));
  }

  useEffect(() => {
    reload();
  }, []);

  function openCreate() {
    setEditingId(null);
    setForm(emptyForm());
    setError("");
    setDialogOpen(true);
  }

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
    setDialogOpen(true);
  }

  function closeDialog() {
    setDialogOpen(false);
    setEditingId(null);
    setForm(emptyForm());
    window.requestAnimationFrame(() => addTriggerRef.current?.focus());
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
      closeDialog();
      reload();
    } catch {
      setError(editingId ? "Could not update service" : "Could not create service");
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="mx-auto grid max-w-4xl gap-6">
      <PageHeader
        title="Service catalog"
        description="Billings pick from active services. Deactivate instead of delete to hide from billing."
        primaryAction={
          <Button ref={addTriggerRef} type="button" onClick={openCreate}>
            Add service
          </Button>
        }
      />

      <Table>
        <TableHeader>
          <TableRow>
            <TableHead>Name</TableHead>
            <TableHead className="text-right">Rate</TableHead>
            <TableHead>HS code</TableHead>
            <TableHead>Active</TableHead>
            <TableHead className="text-right">Actions</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {items.map((item) => (
            <TableRow key={item.id} className={item.isActive ? undefined : "opacity-60"}>
              <TableCell>{item.name}</TableCell>
              <TableCell className="text-right">{item.defaultRate.toFixed(2)}</TableCell>
              <TableCell>{item.hsCode}</TableCell>
              <TableCell>{item.isActive ? "Yes" : "No"}</TableCell>
              <TableCell className="text-right">
                <Button type="button" size="sm" variant="outline" onClick={() => startEdit(item)}>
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
            <DialogTitle>{editingId ? "Edit service" : "Add service"}</DialogTitle>
          </DialogHeader>
          <form onSubmit={onSubmit} className="grid gap-4">
            <div className="grid gap-2">
              <Label htmlFor="cat-name">Name</Label>
              <Input
                id="cat-name"
                value={form.name}
                onChange={(e) => setForm((f) => ({ ...f, name: e.target.value }))}
                required
              />
            </div>
            <div className="grid gap-2">
              <Label htmlFor="cat-rate">Default rate</Label>
              <Input
                id="cat-rate"
                type="number"
                step="0.01"
                value={form.defaultRate}
                onChange={(e) => setForm((f) => ({ ...f, defaultRate: e.target.value }))}
                required
              />
            </div>
            <div className="grid gap-2">
              <Label htmlFor="cat-hs">HS code</Label>
              <Input
                id="cat-hs"
                value={form.hsCode}
                onChange={(e) => setForm((f) => ({ ...f, hsCode: e.target.value }))}
              />
            </div>
            <div className="grid gap-4 sm:grid-cols-2">
              <div className="grid gap-2">
                <Label>Line type</Label>
                <Select
                  value={form.lineType}
                  onValueChange={(v) =>
                    typeof v === "string" && setForm((f) => ({ ...f, lineType: v }))
                  }
                >
                  <SelectTrigger>
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="1">Service</SelectItem>
                    <SelectItem value="2">Goods</SelectItem>
                  </SelectContent>
                </Select>
              </div>
              <div className="grid gap-2">
                <Label htmlFor="cat-sort">Sort order</Label>
                <Input
                  id="cat-sort"
                  type="number"
                  value={form.sortOrder}
                  onChange={(e) => setForm((f) => ({ ...f, sortOrder: e.target.value }))}
                />
              </div>
            </div>
            <label className="flex cursor-pointer items-center gap-2 text-sm">
              <input
                type="checkbox"
                className="size-4 rounded border-input"
                checked={form.isActive}
                onChange={(e) => setForm((f) => ({ ...f, isActive: e.target.checked }))}
              />
              Active on billing picker
            </label>
            {error ? <p className="text-sm text-destructive">{error}</p> : null}
            <DialogFooter className="px-0 pb-0">
              <Button type="button" variant="outline" onClick={closeDialog}>
                Cancel
              </Button>
              <Button type="submit" disabled={busy}>
                {busy ? "Saving…" : editingId ? "Save changes" : "Add service"}
              </Button>
            </DialogFooter>
          </form>
        </DialogContent>
      </Dialog>

      {error && !dialogOpen ? <p className="text-sm text-destructive">{error}</p> : null}
    </div>
  );
}