import { useEffect, useMemo, useState } from "react";
import { FIELD_LIMITS, FORM_HINTS } from "@/lib/validation/fieldLimits";
import { searchPatients, type Patient } from "@/features/patients/api";

type BillingPrefill = { patient: Patient; nonce: number };

type BillingEntryFormProps = {
  prefill?: BillingPrefill | null;
  onPrefillConsumed?: () => void;
  onBillPatient?: (patient: Patient) => void;
};
import { computeBillingTotals, requiresFbrPosting } from "../lib/billingCalculations";
import { fetchCatalogServices, type CatalogService } from "@/features/catalog/api";
import { fetchTenantOutlets, getBillingOutletId, setBillingOutletId, type TenantOutlet } from "@/features/outlets/api";
import { createBilling, getBilling } from "../api";
import { InvoiceDetailModal } from "./InvoiceDetailModal";
import { InvoiceLookupBar } from "./InvoiceLookupBar";
import { RecentInvoicesPanel } from "./RecentInvoicesPanel";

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

export function BillingEntryForm({ prefill = null, onPrefillConsumed, onBillPatient }: BillingEntryFormProps = {}) {
  const [query, setQuery] = useState("");
  const [patients, setPatients] = useState<Patient[]>([]);
  const [selected, setSelected] = useState<Patient | null>(null);
  const [catalog, setCatalog] = useState<CatalogService[]>([]);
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
  const [result, setResult] = useState<{ invoiceNumber: string; fiscalStatus: number; fbrIrn?: string | null } | null>(
    null,
  );

  useEffect(() => {
    void fetchCatalogServices()
      .then(setCatalog)
      .catch(() => setCatalog([]));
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
    if (!prefill) return;
    setSelected(prefill.patient);
    setQuery(`${prefill.patient.mrNumber} — ${prefill.patient.name}`);
    setPatients([]);
    setError("");
    onPrefillConsumed?.();
    document.getElementById("billing-entry")?.scrollIntoView({ behavior: "smooth", block: "start" });
  }, [prefill?.nonce, onPrefillConsumed, prefill]);

  useEffect(() => {
    if (query.trim().length < 2) {
      setPatients([]);
      return;
    }
    const handle = window.setTimeout(() => {
      void searchPatients(query).then(setPatients).catch(() => setPatients([]));
    }, 300);
    return () => window.clearTimeout(handle);
  }, [query]);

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
  const praApplicable =
    totals.tax > 0 && selected?.province.toLowerCase() === "punjab";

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

  async function onSubmit(e: React.FormEvent) {
    e.preventDefault();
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
      setShowReceipt(false);
      setResult({
        invoiceNumber: billing.invoiceNumber,
        fiscalStatus: billing.fiscalStatus,
        fbrIrn: billing.fbrIrn,
      });
      setRecentRefresh((n) => n + 1);
    } catch {
      setError("Could not create billing");
    } finally {
      setBusy(false);
    }
  }

  return (
    <>
      <InvoiceLookupBar onFound={(id) => setBrowseInvoiceId(id)} />
      <RecentInvoicesPanel
        outletId={outletId}
        refreshToken={recentRefresh}
        onOpenInvoice={(id) => setBrowseInvoiceId(id)}
        onBillPatient={onBillPatient}
      />
      <form id="billing-entry" onSubmit={onSubmit} style={{ display: "grid", gap: 16, maxWidth: 640 }}>
      <h2>Billing entry</h2>

      {outlets.length > 0 && (
        <label style={{ display: "grid", gap: 4, fontSize: 14 }}>
          Outlet / branch
          <select
            value={outletId}
            onChange={(e) => {
              setOutletId(e.target.value);
              setBillingOutletId(e.target.value);
            }}
          >
            {outlets.map((o) => (
              <option key={o.id} value={o.id}>
                {o.name}
              </option>
            ))}
          </select>
        </label>
      )}

      <section style={{ display: "grid", gap: 8 }}>
        <label>
          Find patient
          <input
            placeholder="Name or MR number (min 2 chars)"
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            style={{ display: "block", width: "100%", marginTop: 4 }}
          />
        </label>
        {patients.length > 0 && (
          <ul style={{ margin: 0, padding: 0, listStyle: "none", border: "1px solid #ddd", borderRadius: 4 }}>
            {patients.map((p) => (
              <li key={p.id}>
                <button
                  type="button"
                  onClick={() => {
                    setSelected(p);
                    setQuery(`${p.mrNumber} — ${p.name}`);
                    setPatients([]);
                  }}
                  style={{
                    width: "100%",
                    textAlign: "left",
                    padding: 8,
                    border: "none",
                    background: selected?.id === p.id ? "#eef6ff" : "white",
                    cursor: "pointer",
                  }}
                >
                  {p.mrNumber} — {p.name} ({p.province})
                </button>
              </li>
            ))}
          </ul>
        )}
        {selected && (
          <p style={{ margin: 0, fontSize: 14, color: "#444" }}>
            Billing for <strong>{selected.name}</strong> — provincial tax uses <strong>{selected.province}</strong>
          </p>
        )}
      </section>

      <section style={{ display: "grid", gap: 8 }}>
        <h3 style={{ margin: 0 }}>Service lines</h3>
        {lines.map((line, index) => (
          <div key={index} style={{ display: "grid", gap: 6 }}>
            {catalog.length > 0 && (
              <select
                value=""
                onChange={(e) => applyCatalogToLine(index, e.target.value)}
                style={{ maxWidth: 320, fontSize: 13 }}
              >
                <option value="">Pick from catalog…</option>
                {catalog.map((s) => (
                  <option key={s.id} value={s.id}>
                    {s.name} — Rs {s.defaultRate.toFixed(2)} (HS {s.hsCode})
                  </option>
                ))}
              </select>
            )}
            <div style={{ display: "grid", gridTemplateColumns: "1fr 72px 120px auto", gap: 8, alignItems: "end" }}>
            <input
              placeholder="Description"
              value={line.description}
              onChange={(e) => updateLine(index, { description: e.target.value })}
              required
            />
            <input
              type="number"
              min={1}
              value={line.quantity}
              onChange={(e) => updateLine(index, { quantity: Number(e.target.value) || 1 })}
            />
            <input
              type="number"
              min={0}
              step="0.01"
              placeholder="Rate (Rs)"
              value={line.rate}
              onChange={(e) => updateLine(index, { rate: e.target.value })}
            />
            <button type="button" onClick={() => removeLine(index)} disabled={lines.length <= 1}>
              Remove
            </button>
            </div>
          </div>
        ))}
        <button type="button" onClick={addLine}>
          Add line
        </button>
      </section>

      <section style={{ padding: 12, background: "#f7f7f7", borderRadius: 4, fontSize: 14 }}>
        <div style={{ display: "flex", justifyContent: "space-between" }}>
          <span>Subtotal</span>
          <span>Rs {totals.subtotal.toFixed(2)}</span>
        </div>
        <div style={{ display: "flex", justifyContent: "space-between" }}>
          <span>Tax</span>
          <span>Rs {totals.tax.toFixed(2)}</span>
        </div>
        <div style={{ display: "flex", justifyContent: "space-between", fontWeight: 600 }}>
          <span>Grand total</span>
          <span>Rs {totals.grandTotal.toFixed(2)}</span>
        </div>
        <p style={{ margin: "8px 0 0", fontSize: 12, color: "#666" }}>
          {fbrRequired
            ? `FBR posting applies (≥ Rs ${FIELD_LIMITS.minFeeForFbr}). ${FORM_HINTS.fee}`
            : `Below FBR threshold (Rs ${FIELD_LIMITS.minFeeForFbr}).`}
        </p>
      </section>

      {fbrRequired && (
        <label style={{ display: "flex", gap: 8, alignItems: "center" }}>
          <input type="checkbox" checked={submitToFbr} onChange={(e) => setSubmitToFbr(e.target.checked)} />
          Queue FBR submission (requires MedTax.Workers running)
        </label>
      )}

      {praApplicable && (
        <label style={{ display: "flex", gap: 8, alignItems: "center" }}>
          <input type="checkbox" checked={submitToProvincial} onChange={(e) => setSubmitToProvincial(e.target.checked)} />
          Queue Punjab PRA eIMS submission (mock until `Pra:BaseUrl` is configured)
        </label>
      )}

      <button type="submit" disabled={busy}>
        {busy ? "Saving…" : "Create invoice"}
      </button>

      {error && <p style={{ color: "crimson" }}>{error}</p>}

      {result && (
        <div style={{ padding: 12, border: "1px solid #9c9", borderRadius: 4, background: "#f8fff8" }}>
          <p style={{ margin: 0 }}>
            Invoice <strong>{result.invoiceNumber}</strong> — FBR: {FISCAL_LABEL[result.fiscalStatus] ?? result.fiscalStatus}
          </p>
          {result.fbrIrn && <p style={{ margin: "4px 0 0" }}>IRN: {result.fbrIrn}</p>}
          {submitToFbr && result.fiscalStatus === 1 && (
            <p style={{ margin: "4px 0 0", fontSize: 12 }}>Waiting for worker… start Workers project if status stays pending.</p>
          )}
          {createdId && (
            <button type="button" style={{ marginTop: 8 }} onClick={() => setShowReceipt(true)}>
              View / print receipt
            </button>
          )}
        </div>
      )}

      {showReceipt && createdId && (
        <InvoiceDetailModal billingId={createdId} onClose={() => setShowReceipt(false)} />
      )}
    </form>
      {browseInvoiceId && (
        <InvoiceDetailModal
          billingId={browseInvoiceId}
          onClose={() => {
            setBrowseInvoiceId(null);
            setRecentRefresh((n) => n + 1);
          }}
        />
      )}
    </>
  );
}