import { useEffect, useMemo, useState } from "react";
import { Button } from "@/components/ui/button";
import { getPatient, type Patient } from "@/features/patients/api";
import { fetchBillingLedger, type BillingLedgerRow } from "@/features/reports/api";
import { FBR_STATUS_SHORT } from "../constants/fiscalStatusLabels";
import { formatBillingMoney } from "../utils/formatBillingMoney";
import { recentInvoicesSevenDayRange } from "../utils/recentInvoicesDateRange";

type RecentInvoicesListProps = {
  outletId: string;
  refreshToken?: number;
  onOpenInvoice: (billingId: string) => void;
  onBillPatient?: (patient: Patient) => void;
};

export function RecentInvoicesList({
  outletId,
  refreshToken = 0,
  onOpenInvoice,
  onBillPatient,
}: RecentInvoicesListProps) {
  const [rows, setRows] = useState<BillingLedgerRow[]>([]);
  const [error, setError] = useState("");
  const [billingPatientId, setBillingPatientId] = useState<string | null>(null);

  const range = useMemo(() => recentInvoicesSevenDayRange(), []);

  useEffect(() => {
    void fetchBillingLedger({
      ...range,
      outletId: outletId || undefined,
    })
      .then((list) => {
        const sorted = [...list].sort((a, b) =>
          (b.invoiceDate ?? "").localeCompare(a.invoiceDate ?? ""),
        );
        setRows(sorted.slice(0, 12));
        setError("");
      })
      .catch(() => {
        setRows([]);
        setError("Could not load recent invoices");
      });
  }, [outletId, range, refreshToken]);

  return (
    <div className="space-y-2">
      {error ? <p className="text-sm text-destructive">{error}</p> : null}
      {!error && rows.length === 0 ? (
        <p className="text-sm text-muted-foreground">No invoices in this period.</p>
      ) : null}
      {rows.length > 0 ? (
        <ul className="max-h-64 divide-y overflow-y-auto rounded-lg border">
          {rows.map((row) => (
            <li key={row.id} className="flex flex-wrap items-center justify-between gap-2 px-3 py-2.5 text-sm">
              <button
                type="button"
                className="min-w-0 flex-1 text-left hover:underline"
                onClick={() => onOpenInvoice(row.id)}
              >
                <span className="font-mono text-xs">{row.invoiceNumber}</span>
                <span className="text-muted-foreground"> · </span>
                <span>{row.patientName}</span>
                <span className="text-muted-foreground"> · </span>
                <span className="tabular-nums">{formatBillingMoney(row.grandTotal)}</span>
                <span className="text-muted-foreground"> · </span>
                <span>{FBR_STATUS_SHORT[row.fiscalStatus] ?? row.fiscalStatus}</span>
              </button>
              {onBillPatient ? (
                <Button
                  type="button"
                  size="sm"
                  variant="ghost"
                  className="h-8 shrink-0"
                  disabled={billingPatientId === row.patientId}
                  onClick={() => {
                    setBillingPatientId(row.patientId);
                    void getPatient(row.patientId)
                      .then((p) => onBillPatient(p))
                      .catch(() => setError("Could not load patient for billing"))
                      .finally(() => setBillingPatientId(null));
                  }}
                >
                  {billingPatientId === row.patientId ? "…" : "Bill"}
                </Button>
              ) : null}
            </li>
          ))}
        </ul>
      ) : null}
    </div>
  );
}

export function recentInvoicesPanelDescription(outletId: string): string {
  const range = recentInvoicesSevenDayRange();
  const outletHint = outletId ? "Selected outlet" : "All outlets";
  return `${range.from} → ${range.to} · ${outletHint}`;
}