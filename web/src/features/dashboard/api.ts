import { apiFetch } from "@/lib/api";

export type DashboardSummary = {
  asOfDate: string;
  periodFrom: string;
  periodTo: string;
  todayInvoiceCount: number;
  todaySubtotal: number;
  todayTax: number;
  todayGrandTotal: number;
  fiscalPendingCount: number;
  fiscalFailedCount: number;
  fiscalPostedLast30Days: number;
  provincialSubmissionsToday: number;
  provincialFailedLast30Days: number;
  provincialPostedLast30Days: number;
  provincialTaxToday: number;
  provincialTaxLast30Days: number;
  provincialTaxableInvoicesLast30Days: number;
  outboxPendingCount: number;
  fbrActiveTokenExpiresAt?: string | null;
  fbrTokenAlert?: string | null;
  monthlyRevenue: MonthlyRevenuePoint[];
  outletRevenueLast30Days: OutletRevenuePoint[];
};

export type OutletRevenuePoint = {
  outletName: string;
  invoiceCount: number;
  grandTotal: number;
};

export type MonthlyRevenuePoint = {
  month: string;
  invoiceCount: number;
  grandTotal: number;
};

export type DashboardQuery = {
  from?: string;
  to?: string;
  outletId?: string;
};

export type WorkerHealth = {
  reachable: boolean;
  status: string;
  role?: string | null;
  lastDispatchUtc?: string | null;
  reason?: string | null;
};

export async function fetchWorkerHealth(): Promise<WorkerHealth> {
  const res = await apiFetch("/api/v1/ops/worker-health");
  return res.json();
}

export async function fetchDashboard(query: DashboardQuery = {}): Promise<DashboardSummary> {
  const params = new URLSearchParams();
  if (query.from) params.set("from", query.from);
  if (query.to) params.set("to", query.to);
  if (query.outletId) params.set("outletId", query.outletId);
  const qs = params.toString();
  const res = await apiFetch(`/api/v1/reports/dashboard${qs ? `?${qs}` : ""}`);
  return res.json();
}