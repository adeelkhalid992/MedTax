import type { BillingLedgerRow } from "@/features/reports/api";
import { addDaysIso, dayOfMonthLabel } from "@/lib/businessCalendar";

export type InvoiceTableFilter = "all" | "needs-action" | "failed";

export function ledgerRowHasFbrFailure(row: BillingLedgerRow): boolean {
  return row.fiscalStatus === 3 || row.latestCreditNoteFiscalStatus === 3;
}

export function ledgerRowHasFbrPending(row: BillingLedgerRow): boolean {
  return row.fiscalStatus === 1 || row.latestCreditNoteFiscalStatus === 1;
}

export function ledgerRowHasPraFailure(row: BillingLedgerRow): boolean {
  return row.invoicePraFailed === true || row.creditNotePraFailed === true;
}

export function ledgerRowNeedsAction(row: BillingLedgerRow): boolean {
  return ledgerRowHasFbrFailure(row) || ledgerRowHasFbrPending(row) || ledgerRowHasPraFailure(row);
}

export function filterLedgerRows(rows: BillingLedgerRow[], filter: InvoiceTableFilter): BillingLedgerRow[] {
  if (filter === "failed") {
    return rows.filter((r) => ledgerRowHasFbrFailure(r) || ledgerRowHasPraFailure(r));
  }
  if (filter === "needs-action") {
    return rows.filter(ledgerRowNeedsAction);
  }
  return rows;
}

export type DailyRevenuePoint = { date: string; label: string; total: number };

export function buildDailyRevenueSeries(
  rows: BillingLedgerRow[],
  endDateIso: string,
  dayCount = 14,
): DailyRevenuePoint[] {
  const totals = new Map<string, number>();
  for (const row of rows) {
    if (!row.invoiceDate) continue;
    totals.set(row.invoiceDate, (totals.get(row.invoiceDate) ?? 0) + row.grandTotal);
  }

  const endIso = endDateIso || "";
  const points: DailyRevenuePoint[] = [];

  for (let i = dayCount - 1; i >= 0; i--) {
    const iso = endIso ? addDaysIso(endIso, -i) : "";
    points.push({
      date: iso,
      label: iso ? dayOfMonthLabel(iso) : "",
      total: iso ? (totals.get(iso) ?? 0) : 0,
    });
  }

  return points;
}

export function praStatusLabel(row: BillingLedgerRow): string {
  if (row.taxAmount <= 0) return "Not required";
  if (row.invoicePraFailed == null) return "Pending";
  return row.invoicePraFailed ? "Failed" : "Posted";
}

export const FBR_STATUS_LABEL: Record<number, string> = {
  0: "Not required",
  1: "Pending",
  2: "Posted",
  3: "Failed",
};