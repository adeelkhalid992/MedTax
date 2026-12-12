import { useEffect, useMemo, useRef, useState } from "react";
import { toast } from "sonner";
import { CollapsibleSection } from "@/components/CollapsibleSection";
import { PageHeader } from "@/components/PageHeader";
import { BillingFormSkeleton } from "@/components/skeletons/BillingFormSkeleton";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { PatientRegisterSheet } from "@/features/patients/components/PatientRegisterSheet";
import { PatientSearchCombobox } from "@/features/patients/components/PatientSearchCombobox";
import type { Patient } from "@/features/patients/api";
import { fetchCatalogServices, type CatalogService } from "@/features/catalog/api";
import { fetchTenantOutlets, getBillingOutletId, setBillingOutletId, type TenantOutlet } from "@/features/outlets/api";
import { FIELD_LIMITS, FORM_HINTS } from "@/lib/validation/fieldLimits";
import { computeBillingTotals, requiresFbrPosting } from "../lib/billingCalculations";
import { createBilling, getBilling } from "../api";
import { InvoiceDetailModal } from "./InvoiceDetailModal";
import { InvoiceLookupBar } from "./InvoiceLookupBar";
import { RecentInvoicesPanel } from "./RecentInvoicesPanel";

type BillingPrefill = { patient: Patient; nonce: number };

type BillingEntryFormProps = {
  prefill?: BillingPrefill | null;
  onPrefillConsumed?: () => void;
  onBillPatient?: (patient: Patient) => void;
  printRequestNonce?: number;
};

type LineDraft = { description: string; quantity: number; rate: string; hsCode: string; lineType: number };

const FISCAL_LABEL: Record<number, string> = {
  0: "Not required",
  1: "Pending (queued)",
  2: "Posted to FBR",
  3: "FBR failed",
};

function emptyLine(): LineDraft {
  return { description: "", quantity: 1, rate: "", hsCode: "998314", lineType: 1 };
}

export function BillingEntryForm({
  prefill = null,
  onPrefillConsumed,
  onBillPatient,
  printRequestNonce = 0,
}: BillingEntryFormProps = {}) {
  const patientInputRef = useRef<HTMLInputElement>(null);
  const registerTriggerRef = useRef<HTMLButtonElement>(null);

  const [selected, setSelected] = useState<Patient | null>(null);
  const [catalog, setCatalog] = useState<CatalogService[]>([]);
  const [catalogLoading, setCatalogLoading] = useState(true);
  const [lines, setLines] = useState<LineDraft[]>([emptyLine()]);
  const [outlets, setOutlets] = useState<TenantOutlet[]>([]);
  const [outletId, setOutletId] = useState(() => getBillingOutletId());
  const [submitToFbr, setSubmitToFbr] = useState(true);
  const [submitToProvincial, setSubmitToProvincial] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [createdId, setCreatedId] = useState<string | null>(null);
  const [showReceipt, setShowReceipt] = useState(false);
  const [browseInvoiceId, setBrowseInvoiceId] = useState<string | null>(null);
  const [recentRefresh, setRecentRefresh] = useState(0);
  const [registerOpen, setRegisterOpen] = useState(false);
  const [registerPrefillName, setRegisterPrefillName] = useState("");
  const [result, setResult] = useState<{ invoiceNumber: string; fiscalStatus: number; fbrIrn?: string | null } | null>(
    null,
  );

  useEffect(() => {
    void fetchCatalogServices()
      .then(setCatalog)
      .catch(() => setCatalog([]))
      .finally(() => setCatalogLoading(false));
    void fetchTenantOutlets()
      .then((list) => {
        setOutlets(list);
        const current = getBillingOutletId();
        if (list.length > 0 && !list.some((o) => o.id === current)) {
          setOutletId(list[0].id);
          setBillingOutletId(list[0].id);
        }
      })
      .catch(() => setOutlets([]));
  }, []);

  useEffect(() => {
    if (!printRequestNonce || !createdId) return;
    setShowReceipt(true);
  }, [printRequestNonce, createdId]);

  useEffect(() => {
    if (!prefill) return;
    setSelected(prefill.patient);
    setError("");
    setResult(null);
    onPrefillConsumed?.();
    document.getElementById("billing-entry")?.scrollIntoView({ behavior: "smooth", block: "start" });
    window.requestAnimationFrame(() => patientInputRef.current?.focus());
  }, [prefill?.nonce, onPrefillConsumed, prefill]);

  const numericLines = useMemo(
    () =>
      lines
        .filter((l) => l.description.trim())
        .map((l) => ({
          description: l.description.trim(),
          quantity: Math.max(1, l.quantity),
          rate: Number.parseFloat(l.rate) || 0,
          hsCode: l.hsCode,
          lineType: l.lineType,
        })),
    [lines],
  );

  const totals = useMemo(
    () => (selected ? computeBillingTotals(numericLines, selected.province) : { subtotal: 0, tax: 0, grandTotal: 0 }),
    [numericLines, selected],
  );

  const fbrRequired = requiresFbrPosting(totals.grandTotal);
  const praApplicable = totals.tax > 0 && selected?.province.toLowerCase() === "punjab";

  useEffect(() => {
    if (!fbrRequired) setSubmitToFbr(false);
  }, [fbrRequired]);

  useEffect(() => {
    if (!createdId || !result || result.fiscalStatus !== 1 || !submitToFbr) return;
    let attempts = 0;
    const timer = window.setInterval(() => {
      attempts += 1;
      void getBilling(createdId)
        .then((b) => {
          if (b.fiscalStatus !== 1) {
            setResult({ invoiceNumber: b.invoiceNumber, fiscalStatus: b.fiscalStatus, fbrIrn: b.fbrIrn });
            window.clearInterval(timer);
          }
        })
        .catch(() => {});
      if (attempts >= 24) window.clearInterval(timer);
    }, 2500);
    return () => window.clearInterval(timer);
  }, [createdId, result, submitToFbr]);

  function resetForNextInvoice() {
    setSelected(null);
    setLines([emptyLine()]);
    setError("");
    window.requestAnimationFrame(() => patientInputRef.current?.focus());
  }

  function updateLine(index: number, patch: Partial<LineDraft>) {
    setLines((prev) => prev.map((row, i) => (i === index ? { ...row, ...patch } : row)));
  }

  function applyCatalogToLine(index: number, serviceId: string) {
    if (!serviceId) return;
    const item = catalog.find((s) => s.id === serviceId);
    if (!item) return;
    updateLine(index, {
      description: item.name,
      rate: String(item.defaultRate),
      hsCode: item.hsCode,
      lineType: item.lineType,
    });
  }

  function addLine() {
    setLines((prev) => [...prev, emptyLine()]);
  }

  function removeLine(index: number) {
    setLines((prev) => (prev.length <= 1 ? prev : prev.filter((_, i) => i !== index)));
  }

  async function submitInvoice(openPrint: boolean) {
    setError("");
    if (!selected) {
      setError("Select a patient");
      return;
    }
    if (numericLines.length === 0) {
      setError("Add at least one service line");
      return;
    }
    for (const line of numericLines) {
      if (line.rate < 0 || line.rate > FIELD_LIMITS.maxFee) {
        setError("Invalid fee on a line");
        return;
      }
    }
    setBusy(true);
    try {
      const billing = await createBilling(selected.id, numericLines, {
        outletId,
        submitToFbr: fbrRequired && submitToFbr,
        submitToProvincial: praApplicable && submitToProvincial,
      });
      setCreatedId(billing.id);
      setResult({
        invoiceNumber: billing.invoiceNumber,
        fiscalStatus: billing.fiscalStatus,
        fbrIrn: billing.fbrIrn,
      });
      setRecentRefresh((n) => n + 1);
      toast.success("Invoice created", { description: billing.invoiceNumber });
      resetForNextInvoice();
      if (openPrint) {
        setShowReceipt(true);
      }
    } catch {
      setError("Could not create billing");
      toast.error("Could not create billing");
    } finally {
      setBusy(false);
    }
  }

  if (catalogLoading && catalog.length === 0) {
    return <BillingFormSkeleton />;
  }

  return (
    <div className="mx-auto grid max-w-2xl gap-6">
      <PageHeader
        title="New invoice"
        description="Find or register a patient, add services, and queue FBR/PRA where required."
        secondaryActions={
          <Button
            ref={registerTriggerRef}
            type="button"
            variant="outline"
            size="sm"
            onClick={() => {
              setRegisterPrefillName("");
              setRegisterOpen(true);
            }}
          >
            Register patient
          </Button>
        }
      />

      <PatientRegisterSheet
        open={registerOpen}
        onOpenChange={setRegisterOpen}
        initialName={registerPrefillName}
        returnFocusRef={registerTriggerRef}
        onRegistered={(p) => setSelected(p)}
      />

      <form
        id="billing-entry"
        className="grid gap-6"
        onSubmit={(e) => {
          e.preventDefault();
          void submitInvoice(false);
        }}
      >
        <Card>
          <CardContent className="grid gap-6 pt-6">
            {outlets.length > 0 ? (
              <div className="grid gap-2">
                <Label htmlFor="billing-outlet">Outlet / branch</Label>
                <Select
                  value={outletId}
                  onValueChange={(v) => {
                    if (!v) return;
                    setOutletId(v);
                    setBillingOutletId(v);
                  }}
                >
                  <SelectTrigger id="billing-outlet">
                    <SelectValue placeholder="Select outlet" />
                  </SelectTrigger>
                  <SelectContent>
                    {outlets.map((o) => (
                      <SelectItem key={o.id} value={o.id}>
                        {o.name}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
                <p className="text-xs text-muted-foreground">Selection is remembered for your next invoice.</p>
              </div>
            ) : null}

            <PatientSearchCombobox
              selected={selected}
              onSelect={setSelected}
              inputRef={patientInputRef}
              enableInlineRegister
              onRequestRegisterDialog={(name) => {
                setRegisterPrefillName(name);
                setRegisterOpen(true);
              }}
            />

            <div className="grid gap-3">
              <h3 className="text-base font-semibold">Service lines</h3>
              <div className="grid gap-4">
                {lines.map((line, index) => (
                  <div key={index} className="grid gap-3 rounded-lg border p-3">
                    {catalog.length > 0 ? (
                      <Select onValueChange={(v) => typeof v === "string" && applyCatalogToLine(index, v)}>
                        <SelectTrigger>
                          <SelectValue placeholder="Pick from catalog…" />
                        </SelectTrigger>
                        <SelectContent>
                          {catalog.map((s) => (
                            <SelectItem key={s.id} value={s.id}>
                              {s.name} — Rs {s.defaultRate.toFixed(2)} (HS {s.hsCode})
                            </SelectItem>
                          ))}
                        </SelectContent>
                      </Select>
                    ) : null}
                    <div className="grid gap-2 sm:grid-cols-[1fr_72px_120px_auto] sm:items-end">
                      <div className="grid gap-1.5">
                        <Label className="sm:sr-only">Description</Label>
                        <Input
                          placeholder="Description"
                          value={line.description}
                          onChange={(e) => updateLine(index, { description: e.target.value })}
                          required
                        />
                      </div>
                      <div className="grid gap-1.5">
                        <Label className="text-xs">Qty</Label>
                        <Input
                          type="number"
                          min={1}
                          value={line.quantity}
                          onChange={(e) => updateLine(index, { quantity: Number(e.target.value) || 1 })}
                        />
                      </div>
                      <div className="grid gap-1.5">
                        <Label className="text-xs">Rate (Rs)</Label>
                        <Input
                          type="number"
                          min={0}
                          step="0.01"
                          value={line.rate}
                          onChange={(e) => updateLine(index, { rate: e.target.value })}
                        />
                      </div>
                      <Button type="button" variant="outline" size="sm" onClick={() => removeLine(index)} disabled={lines.length <= 1}>
                        Remove
                      </Button>
                    </div>
                  </div>
                ))}
                <Button type="button" variant="secondary" size="sm" className="w-fit" onClick={addLine}>
                  Add line
                </Button>
              </div>
            </div>

            <div className="rounded-lg bg-muted/50 p-4 text-sm">
              <div className="flex justify-between gap-4">
                <span>Subtotal</span>
                <span>Rs {totals.subtotal.toFixed(2)}</span>
              </div>
              <div className="flex justify-between gap-4">
                <span>Tax</span>
                <span>Rs {totals.tax.toFixed(2)}</span>
              </div>
              <div className="flex justify-between gap-4 font-semibold">
                <span>Grand total</span>
                <span>Rs {totals.grandTotal.toFixed(2)}</span>
              </div>
              <p className="mt-2 text-xs text-muted-foreground">
                {fbrRequired
                  ? `FBR posting applies (≥ Rs ${FIELD_LIMITS.minFeeForFbr}). ${FORM_HINTS.fee}`
                  : `Below FBR threshold (Rs ${FIELD_LIMITS.minFeeForFbr}).`}
              </p>
            </div>

            {fbrRequired ? (
              <label className="flex cursor-pointer items-center gap-2 text-sm">
                <input
                  type="checkbox"
                  className="size-4 rounded border-input"
                  checked={submitToFbr}
                  onChange={(e) => setSubmitToFbr(e.target.checked)}
                />
                Queue FBR submission (requires MedTax.Workers running)
              </label>
            ) : null}

            {praApplicable ? (
              <label className="flex cursor-pointer items-center gap-2 text-sm">
                <input
                  type="checkbox"
                  className="size-4 rounded border-input"
                  checked={submitToProvincial}
                  onChange={(e) => setSubmitToProvincial(e.target.checked)}
                />
                Queue Punjab PRA eIMS submission
              </label>
            ) : null}

            <div className="flex flex-wrap gap-2">
              <Button type="submit" disabled={busy}>
                {busy ? "Saving…" : "Create invoice"}
              </Button>
              <Button type="button" variant="default" disabled={busy} onClick={() => void submitInvoice(true)}>
                {busy ? "Saving…" : "Create & print"}
              </Button>
            </div>

            {error ? <p className="text-sm text-destructive">{error}</p> : null}
          </CardContent>
        </Card>
      </form>

      {result && createdId ? (
        <Alert className="border-success/30 bg-success/10">
          <AlertTitle>Invoice created</AlertTitle>
          <AlertDescription className="space-y-2">
            <p>
              <strong>{result.invoiceNumber}</strong> — FBR: {FISCAL_LABEL[result.fiscalStatus] ?? result.fiscalStatus}
            </p>
            {result.fbrIrn ? <p className="text-sm">IRN: {result.fbrIrn}</p> : null}
            {submitToFbr && result.fiscalStatus === 1 ? (
              <p className="text-xs text-muted-foreground">
                Waiting for worker… start Workers project if status stays pending.
              </p>
            ) : null}
            <div className="flex flex-wrap gap-2">
              <Button type="button" size="sm" variant="outline" onClick={() => setShowReceipt(true)}>
                View receipt
              </Button>
            </div>
          </AlertDescription>
        </Alert>
      ) : null}

      <RecentInvoicesPanel
        outletId={outletId}
        refreshToken={recentRefresh}
        onOpenInvoice={(id) => setBrowseInvoiceId(id)}
        onBillPatient={onBillPatient}
      />

      <CollapsibleSection title="Look up invoice by number" defaultOpen={false}>
        <InvoiceLookupBar onFound={(id) => setBrowseInvoiceId(id)} />
      </CollapsibleSection>

      {showReceipt && createdId ? (
        <InvoiceDetailModal billingId={createdId} onClose={() => setShowReceipt(false)} />
      ) : null}
      {browseInvoiceId ? (
        <InvoiceDetailModal
          billingId={browseInvoiceId}
          onClose={() => {
            setBrowseInvoiceId(null);
            setRecentRefresh((n) => n + 1);
          }}
        />
      ) : null}
    </div>
  );
}