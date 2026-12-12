import { useEffect, useMemo, useState } from "react";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { fbrStatusVariant } from "@/lib/fiscalStatus";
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
    <Dialog open onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="max-h-[90vh] max-w-2xl overflow-y-auto sm:max-w-2xl">
        <div className="invoice-print space-y-4">
        {error ? (
          <Alert variant="destructive">
            <AlertDescription>{error}</AlertDescription>
          </Alert>
        ) : null}
        {!detail && !error ? <p className="text-sm text-muted-foreground">Loading invoice…</p> : null}
        {detail ? (
          <>
            <DialogHeader>
              <DialogTitle>Invoice {detail.invoiceNumber}</DialogTitle>
              <DialogDescription>
                {detail.invoiceDate} · {detail.patientName} ({detail.mrNumber})
              </DialogDescription>
            </DialogHeader>
            <div className="flex flex-wrap items-center gap-2 text-sm">
              <Badge variant={fbrStatusVariant(detail.fiscalStatus)}>
                FBR: {FISCAL_LABEL[detail.fiscalStatus] ?? detail.fiscalStatus}
              </Badge>
              {detail.fbrIrn ? <span className="font-mono text-xs">IRN {detail.fbrIrn}</span> : null}
              {detail.invoicePraFailed === true ? <Badge variant="destructive">PRA Failed</Badge> : null}
              {detail.invoicePraFailed === false ? <Badge variant="success">PRA Posted</Badge> : null}
            </div>
            {detail.hasCreditNote && detail.creditNoteNumber ? (
              <p className="text-sm text-success">
                Credit note{detail.creditNoteCount > 1 ? `s (${detail.creditNoteCount})` : ""} {detail.creditNoteNumber}
              </p>
            ) : null}
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>Service</TableHead>
                  <TableHead className="text-right">Qty</TableHead>
                  <TableHead className="text-right">Rate</TableHead>
                  <TableHead className="text-right">Tax</TableHead>
                  <TableHead className="text-right">Line total</TableHead>
                  {detail.canIssueMoreCredit ? <TableHead className="text-right">Credit qty</TableHead> : null}
                </TableRow>
              </TableHeader>
              <TableBody>
                {detail.lines.map((line) => (
                  <TableRow key={line.id}>
                    <TableCell>{line.description}</TableCell>
                    <TableCell className="text-right">{line.quantity}</TableCell>
                    <TableCell className="text-right">{money(line.rate)}</TableCell>
                    <TableCell className="text-right">{money(line.taxAmount)}</TableCell>
                    <TableCell className="text-right">{money(line.amount + line.taxAmount)}</TableCell>
                    {detail.canIssueMoreCredit ? (
                      <TableCell className="text-right">
                        <Input
                          type="number"
                          className="ml-auto w-16"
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
                          aria-label={`Credit quantity for ${line.description}`}
                        />
                      </TableCell>
                    ) : null}
                  </TableRow>
                ))}
              </TableBody>
            </Table>
            <footer className="mt-4 text-right text-sm">
              <div>Subtotal: {money(detail.subtotal)}</div>
              <div>Tax: {money(detail.taxAmount)}</div>
              <strong style={{ fontSize: 18, display: "block", marginTop: 8 }}>
                Grand total: {money(detail.grandTotal)}
              </strong>
            </footer>
            {(detail.fiscalStatus === 3 || detail.invoicePraFailed === true) ? (
              <div className="mt-3 flex flex-wrap gap-2">
                {detail.fiscalStatus === 3 ? (
                  <Button
                    type="button"
                    size="sm"
                    variant="outline"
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
                  </Button>
                ) : null}
                {detail.invoicePraFailed === true ? (
                  <Button
                    type="button"
                    size="sm"
                    variant="outline"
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
                  </Button>
                ) : null}
                <span className="self-center text-xs text-muted-foreground">
                  Re-queues outbox messages; run workers to process.
                </span>
              </div>
            ) : null}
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
                <h3 style={{ margin: 0, fontSize: 15 }}>Credit Note</h3>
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
                  placeholder="Reason (Required)"
                  rows={2}
                  style={{ resize: "vertical" }}
                />
                <button type="submit" disabled={creditBusy}>
                  {creditBusy ? "Issuing…" : "Issue credit note"}
                </button>
              </form>
            )}
            <DialogFooter className="mt-4">
              <Button type="button" variant="outline" onClick={() => window.print()}>
                Print receipt
              </Button>
              <Button type="button" onClick={onClose}>
                Close
              </Button>
            </DialogFooter>
          </>
        ) : null}
        </div>
      </DialogContent>
    </Dialog>
  );
}