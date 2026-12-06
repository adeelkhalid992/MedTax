import { useEffect, useMemo, useState } from "react";
import { FIELD_LIMITS } from "@/lib/validation/fieldLimits";
import {
  createCreditNote,
  getBillingDetail,
  retryCreditFbrPosting,
  retryCreditPraPosting,
  retryFbrPosting,
  retryPraPosting,
  type BillingDetail,
} from "../api";

const FISCAL_LABEL: Record<number, string> = {
  0: "Not required",
  1: "Pending",
  2: "Posted",
  3: "Failed",
};

type Props = {
  billingId: string;
  onClose: () => void;
};

function money(n: number) {
  return `Rs ${n.toFixed(2)}`;
}

export function InvoiceDetailModal({ billingId, onClose }: Props) {
  const [detail, setDetail] = useState<BillingDetail | null>(null);
  const [error, setError] = useState("");
  const [creditReason, setCreditReason] = useState("");
  const [creditBusy, setCreditBusy] = useState(false);
  const [retryCreditBusy, setRetryCreditBusy] = useState(false);
  const [retryPraBusy, setRetryPraBusy] = useState(false);
  const [retryInvoiceFbrBusy, setRetryInvoiceFbrBusy] = useState(false);
  const [retryInvoicePraBusy, setRetryInvoicePraBusy] = useState(false);
  const [lineCreditQty, setLineCreditQty] = useState<Record<string, number>>({});

  useEffect(() => {
    void getBillingDetail(billingId)
      .then((d) => {
        setDetail(d);
        const init: Record<string, number> = {};
        for (const line of d.lines) {
          init[line.id] = d.canIssueMoreCredit ? line.creditRemainingQuantity : 0;
        }
        setLineCreditQty(init);
      })
      .catch(() => setError("Could not load invoice"));
  }, [billingId]);

  const creditPreview = useMemo(() => {
    if (!detail) return null;
    let sub = 0;
    let tax = 0;
    for (const line of detail.lines) {
      const qty = lineCreditQty[line.id] ?? 0;
      if (qty <= 0) continue;
      const amount = Math.round(line.rate * qty * 100) / 100;
      const lineTax =
        line.taxRatePercent > 0 ? Math.round(amount * line.taxRatePercent * 100) / 10000 : 0;
      sub += amount;
      tax += lineTax;
    }
    return { sub, tax, grand: sub + tax };
  }, [detail, lineCreditQty]);

  return (
    <div
      role="dialog"
      aria-modal
      style={{
        position: "fixed",
        inset: 0,
        background: "rgba(0,0,0,0.45)",
        display: "grid",
        placeItems: "center",
        padding: 16,
        zIndex: 1000,
      }}
      onClick={onClose}
    >
      <div
        className="invoice-print"
        style={{
          background: "#fff",
          borderRadius: 12,
          maxWidth: 560,
          width: "100%",
          maxHeight: "90vh",
          overflow: "auto",
          padding: 24,
          boxShadow: "0 8px 32px rgba(0,0,0,0.15)",
        }}
        onClick={(e) => e.stopPropagation()}
      >
        {error && <p style={{ color: "crimson" }}>{error}</p>}
        {!detail && !error && <p>Loading invoice…</p>}
        {detail && (
          <>
            <header style={{ marginBottom: 16 }}>
              <h2 style={{ margin: 0 }}>Invoice {detail.invoiceNumber}</h2>
              <p style={{ margin: "6px 0 0", color: "#666", fontSize: 14 }}>
                {detail.invoiceDate} · {detail.patientName} ({detail.mrNumber})
              </p>
              <p style={{ margin: "4px 0 0", fontSize: 14 }}>
                FBR: {FISCAL_LABEL[detail.fiscalStatus] ?? detail.fiscalStatus}
                {detail.fbrIrn ? ` · IRN ${detail.fbrIrn}` : ""}
                {detail.invoicePraFailed === true ? " · PRA failed" : ""}
                {detail.invoicePraFailed === false ? " · PRA posted" : ""}
              </p>
              {detail.hasCreditNote && detail.creditNoteNumber && (
                <div style={{ margin: "6px 0 0", fontSize: 14, color: "#2a7" }}>
                  <div>
                    Credit note{detail.creditNoteCount > 1 ? `s (${detail.creditNoteCount})` : ""}{" "}
                    {detail.creditNoteNumber}
                    {detail.totalCreditedGrandTotal > 0
                      ? ` · ${money(detail.totalCreditedGrandTotal)} credited total`
                      : detail.creditNoteGrandTotal != null
                        ? ` · ${money(detail.creditNoteGrandTotal)} credited`
                        : ""}
                  </div>
                  {detail.creditNoteFiscalStatus != null && (
                    <div style={{ color: "#444", marginTop: 2 }}>
                      FBR: {FISCAL_LABEL[detail.creditNoteFiscalStatus] ?? detail.creditNoteFiscalStatus}
                      {detail.creditNotePraFailed === true ? " · PRA credit failed" : ""}
                      {detail.creditNotePraFailed === false ? " · PRA credit posted" : ""}
                    </div>
                  )}
                </div>
              )}
            </header>
            <table style={{ width: "100%", borderCollapse: "collapse", fontSize: 14 }}>
              <thead>
                <tr style={{ borderBottom: "1px solid #ddd" }}>
                  <th align="left">Service</th>
                  <th align="right">Qty</th>
                  <th align="right">Rate</th>
                  <th align="right">Tax</th>
                  <th align="right">Line total</th>
                  {detail.canIssueMoreCredit && <th align="right">Credit qty</th>}
                </tr>
              </thead>
              <tbody>
                {detail.lines.map((line) => (
                  <tr key={line.id} style={{ borderBottom: "1px solid #eee" }}>
                    <td style={{ padding: "8px 0" }}>{line.description}</td>
                    <td align="right">{line.quantity}</td>
                    <td align="right">{money(line.rate)}</td>
                    <td align="right">{money(line.taxAmount)}</td>
                    <td align="right">{money(line.amount + line.taxAmount)}</td>
                    {detail.canIssueMoreCredit && (
                      <td align="right">
                        <input
                          type="number"
                          min={0}
                          max={line.creditRemainingQuantity}
                          value={lineCreditQty[line.id] ?? 0}
                          onChange={(e) => {
                            const n = Number.parseInt(e.target.value, 10);
                            const qty = Number.isFinite(n)
                              ? Math.min(line.creditRemainingQuantity, Math.max(0, n))
                              : 0;
                            setLineCreditQty((prev) => ({ ...prev, [line.id]: qty }));
                          }}
                          style={{ width: 56 }}
                          aria-label={`Credit quantity for ${line.description}`}
                        />
                      </td>
                    )}
                  </tr>
                ))}
              </tbody>
            </table>
            <footer style={{ marginTop: 16, textAlign: "right", fontSize: 14 }}>
              <div>Subtotal: {money(detail.subtotal)}</div>
              <div>Tax: {money(detail.taxAmount)}</div>
              <strong style={{ fontSize: 18, display: "block", marginTop: 8 }}>
                Grand total: {money(detail.grandTotal)}
              </strong>
            </footer>
            {(detail.fiscalStatus === 3 || detail.invoicePraFailed === true) && (
              <span style={{ display: "flex", gap: 8, marginTop: 12, flexWrap: "wrap" }}>
                {detail.fiscalStatus === 3 && (
                  <button
                    type="button"
                    disabled={retryInvoiceFbrBusy}
                    onClick={() => {
                      setRetryInvoiceFbrBusy(true);
                      setError("");
                      void retryFbrPosting(billingId)
                        .then(() => getBillingDetail(billingId))
                        .then(setDetail)
                        .catch(() => setError("Could not queue invoice FBR retry"))
                        .finally(() => setRetryInvoiceFbrBusy(false));
                    }}
                  >
                    {retryInvoiceFbrBusy ? "Queueing…" : "Retry invoice FBR"}
                  </button>
                )}
                {detail.invoicePraFailed === true && (
                  <button
                    type="button"
                    disabled={retryInvoicePraBusy}
                    onClick={() => {
                      setRetryInvoicePraBusy(true);
                      setError("");
                      void retryPraPosting(billingId)
                        .then(() => getBillingDetail(billingId))
                        .then(setDetail)
                        .catch(() => setError("Could not queue invoice PRA retry"))
                        .finally(() => setRetryInvoicePraBusy(false));
                    }}
                  >
                    {retryInvoicePraBusy ? "Queueing…" : "Retry invoice PRA"}
                  </button>
                )}
                <span style={{ fontSize: 12, color: "#666", alignSelf: "center" }}>
                  Re-queues outbox messages; run workers to process.
                </span>
              </span>
            )}
            {detail.hasCreditNote &&
              (detail.creditNoteFiscalStatus === 3 || detail.creditNotePraFailed === true) && (
              <span style={{ display: "flex", gap: 8, marginTop: 12, flexWrap: "wrap" }}>
                {detail.creditNoteFiscalStatus === 3 && (
                  <button
                    type="button"
                    disabled={retryCreditBusy}
                    onClick={() => {
                      setRetryCreditBusy(true);
                      setError("");
                      void retryCreditFbrPosting(billingId)
                        .then(() => getBillingDetail(billingId))
                        .then(setDetail)
                        .catch(() => setError("Could not queue credit note FBR retry"))
                        .finally(() => setRetryCreditBusy(false));
                    }}
                  >
                    {retryCreditBusy ? "Queueing…" : "Retry credit FBR"}
                  </button>
                )}
                {detail.creditNotePraFailed === true && (
                  <button
                    type="button"
                    disabled={retryPraBusy}
                    onClick={() => {
                      setRetryPraBusy(true);
                      setError("");
                      void retryCreditPraPosting(billingId)
                        .then(() => getBillingDetail(billingId))
                        .then(setDetail)
                        .catch(() => setError("Could not queue credit note PRA retry"))
                        .finally(() => setRetryPraBusy(false));
                    }}
                  >
                    {retryPraBusy ? "Queueing…" : "Retry credit PRA"}
                  </button>
                )}
                <span style={{ fontSize: 12, color: "#666", alignSelf: "center" }}>
                  Re-queues outbox messages; run workers to process.
                </span>
              </span>
            )}
            {detail.canIssueMoreCredit && (
              <form
                style={{ marginTop: 16, display: "grid", gap: 8, paddingTop: 16, borderTop: "1px solid #eee" }}
                onSubmit={(e) => {
                  e.preventDefault();
                  if (creditReason.trim().length < 3) {
                    setError("Enter a reason for the credit note");
                    return;
                  }
                  const selections = detail.lines
                    .map((line) => ({ billingLineId: line.id, quantity: lineCreditQty[line.id] ?? 0 }))
                    .filter((l) => l.quantity > 0);
                  if (selections.length === 0) {
                    setError("Select at least one line with credit quantity");
                    return;
                  }
                  const allRemainingFull = detail.lines.every(
                    (line) =>
                      line.creditRemainingQuantity <= 0 ||
                      (lineCreditQty[line.id] ?? 0) === line.creditRemainingQuantity,
                  );
                  const linesPayload =
                    allRemainingFull &&
                    selections.length ===
                      detail.lines.filter((l) => l.creditRemainingQuantity > 0).length
                      ? undefined
                      : selections;
                  setCreditBusy(true);
                  setError("");
                  void createCreditNote(billingId, creditReason.trim(), linesPayload)
                    .then(() => getBillingDetail(billingId))
                    .then((d) => {
                      setDetail(d);
                      setCreditReason("");
                      const init: Record<string, number> = {};
                      for (const line of d.lines) {
                        init[line.id] = d.canIssueMoreCredit ? line.creditRemainingQuantity : 0;
                      }
                      setLineCreditQty(init);
                    })
                    .catch(() => setError("Could not issue credit note"))
                    .finally(() => setCreditBusy(false));
                }}
              >
                <h3 style={{ margin: 0, fontSize: 15 }}>Credit note</h3>
                <p style={{ margin: 0, fontSize: 13, color: "#666" }}>
                  Adjust <strong>Credit qty</strong> per line (partial or full). If FBR was posted with an IRN, workers
                  queue a PRAL credit note.
                </p>
                {creditPreview && creditPreview.grand > 0 && (
                  <p style={{ margin: 0, fontSize: 13 }}>
                    Credit total preview: {money(creditPreview.grand)} (incl. tax)
                  </p>
                )}
                <textarea
                  value={creditReason}
                  onChange={(e) => setCreditReason(e.target.value.slice(0, FIELD_LIMITS.creditNoteReasonMax))}
                  placeholder="Reason (required)"
                  rows={2}
                  style={{ resize: "vertical" }}
                />
                <button type="submit" disabled={creditBusy}>
                  {creditBusy ? "Issuing…" : "Issue credit note"}
                </button>
              </form>
            )}
            <div style={{ display: "flex", gap: 8, marginTop: 20, justifyContent: "flex-end" }}>
              <button type="button" onClick={() => window.print()}>
                Print receipt
              </button>
              <button type="button" onClick={onClose}>
                Close
              </button>
            </div>
          </>
        )}
      </div>
    </div>
  );
}