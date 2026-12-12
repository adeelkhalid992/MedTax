import type { BillingLedgerRow } from "@/features/reports/api";
import type { DashboardAttentionItem } from "../types/attention";
import { ledgerRowHasFbrFailure, ledgerRowHasPraFailure } from "../dashboardLedger";
import { formatMoney } from "./formatMoney";

function attentionDetail(row: BillingLedgerRow, kind: "fbr" | "pra"): string {
  const base = `${row.patientName} · ${formatMoney(row.grandTotal)}`;
  const err =
    kind === "fbr"
      ? row.latestFiscalErrorMessage?.trim()
      : row.latestProvincialErrorMessage?.trim();
  if (err) return `${base} · ${err}`;
  return base;
}

export function buildAttentionItems(ledger: BillingLedgerRow[], limit = 6): DashboardAttentionItem[] {
  const items: DashboardAttentionItem[] = [];
  for (const row of ledger) {
    if (items.length >= limit) break;
    if (ledgerRowHasFbrFailure(row)) {
      items.push({
        rowId: row.id,
        title: `FBR post failed · ${row.invoiceNumber}`,
        detail: attentionDetail(row, "fbr"),
        badge: "Failed",
        variant: "destructive",
        actionLabel: "Retry",
        kind: "fbr",
        row,
      });
    } else if (ledgerRowHasPraFailure(row)) {
      items.push({
        rowId: row.id,
        title: `PRA post failed · ${row.invoiceNumber}`,
        detail: attentionDetail(row, "pra"),
        badge: "Failed",
        variant: "destructive",
        actionLabel: "Retry",
        kind: "pra",
        row,
      });
    }
  }
  return items;
}