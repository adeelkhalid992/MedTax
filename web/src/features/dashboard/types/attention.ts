import type { BillingLedgerRow } from "@/features/reports/api";

export type DashboardAttentionItem = {
  rowId: string;
  title: string;
  detail: string;
  badge: string;
  variant: "destructive" | "warning";
  actionLabel: string;
  kind: "fbr" | "pra";
  row: BillingLedgerRow;
};