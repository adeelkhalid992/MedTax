import { apiFetch, apiFetchRaw } from "@/lib/api";

export type BillingLedgerRow = {
  id: string;
  invoiceNumber: string;
  invoiceDate: string | null;
  lifecycleStatus: number;
  outletName: string;
  patientId: string;
  patientName: string;
  mrNumber: string;
  grandTotal: number;
  taxAmount: number;
  fiscalStatus: number;
  fbrIrn?: string | null;
  creditNoteCount: number;
  totalCreditedGrandTotal: number;
  canIssueMoreCredit: boolean;
  invoicePraFailed?: boolean | null;
  creditNotePraApplicable: boolean;
  creditNotePraFailed?: boolean | null;
  latestCreditNoteFiscalStatus?: number | null;
  latestFiscalErrorMessage?: string | null;
  latestProvincialErrorMessage?: string | null;
};

export type ReportRange = {
  from?: string;
  to?: string;
  outletId?: string;
  patientId?: string;
  search?: string;
  includeDrafts?: boolean;
};

export async function fetchBillingLedger(range: ReportRange = {}): Promise<BillingLedgerRow[]> {
  const res = await apiFetch(`/api/v1/reports/billing-ledger${reportQuery(range)}`);
  return res.json();
}

export type BillingLedgerPageResult = {
  items: BillingLedgerRow[];
  totalCount: number;
  page: number;
  pageSize: number;
};

export async function fetchBillingLedgerPage(
  params: { search: string; page?: number; pageSize?: number; includeDrafts?: boolean } & Omit<
    ReportRange,
    "search" | "includeDrafts"
  >,
  signal?: AbortSignal,
): Promise<BillingLedgerPageResult> {
  const q = new URLSearchParams();
  const search = params.search.trim();
  if (search.length >= 2) q.set("search", search);
  if (params.from) q.set("from", params.from);
  if (params.to) q.set("to", params.to);
  if (params.outletId) q.set("outletId", params.outletId);
  if (params.patientId) q.set("patientId", params.patientId);
  if (params.includeDrafts) q.set("includeDrafts", "true");
  q.set("page", String(params.page ?? 1));
  q.set("pageSize", String(params.pageSize ?? 10));
  const res = await apiFetch(`/api/v1/reports/billing-ledger/page?${q}`, { signal });
  return res.json();
}

function reportQuery(range: ReportRange = {}) {
  const params = new URLSearchParams();
  if (range.from) params.set("from", range.from);
  if (range.to) params.set("to", range.to);
  if (range.outletId) params.set("outletId", range.outletId);
  if (range.patientId) params.set("patientId", range.patientId);
  if (range.search && range.search.trim().length >= 2) params.set("search", range.search.trim());
  if (range.includeDrafts) params.set("includeDrafts", "true");
  return params.size ? `?${params}` : "";
}

async function downloadReportCsv(path: string, range: ReportRange = {}, fallbackName = "report.csv") {
  const res = await apiFetchRaw(`${path}${reportQuery(range)}`);
  const blob = await res.blob();
  const disposition = res.headers.get("Content-Disposition");
  const fileName = disposition?.match(/filename="?([^"]+)"?/)?.[1] ?? fallbackName;
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = fileName;
  anchor.click();
  URL.revokeObjectURL(url);
}

export async function downloadBillingLedgerCsv(range: ReportRange = {}): Promise<void> {
  await downloadReportCsv(
    "/api/v1/reports/billing-ledger/export",
    range,
    `billing-ledger-${new Date().toISOString().slice(0, 10)}.csv`,
  );
}

export async function downloadFiscalLogCsv(from?: string, to?: string): Promise<void> {
  await downloadReportCsv(
    "/api/v1/reports/fiscal-log/export",
    { from, to },
    `fbr-submission-log-${new Date().toISOString().slice(0, 10)}.csv`,
  );
}

export type ServiceRevenueRow = {
  serviceName: string;
  quantity: number;
  invoiceCount: number;
  subtotal: number;
  taxAmount: number;
  grandTotal: number;
};

export async function fetchServiceRevenue(range: ReportRange = {}): Promise<ServiceRevenueRow[]> {
  const res = await apiFetch(`/api/v1/reports/service-revenue${reportQuery(range)}`);
  return res.json();
}

export async function downloadServiceRevenueCsv(range: ReportRange = {}): Promise<void> {
  await downloadReportCsv(
    "/api/v1/reports/service-revenue/export",
    range,
    `service-revenue-${new Date().toISOString().slice(0, 10)}.csv`,
  );
}

export async function downloadProvincialLogCsv(from?: string, to?: string): Promise<void> {
  await downloadReportCsv(
    "/api/v1/reports/provincial-log/export",
    { from, to },
    `pra-submission-log-${new Date().toISOString().slice(0, 10)}.csv`,
  );
}

export async function fetchFiscalLog(from?: string, to?: string) {
  const res = await apiFetch(`/api/v1/reports/fiscal-log${reportQuery({ from, to })}`);
  return res.json();
}

export type ProvincialLogRow = {
  billingId: string;
  retryBillingId: string;
  invoiceNumber: string;
  rail: string;
  success: boolean;
  referenceNo?: string | null;
  errorMessage?: string | null;
};

export async function fetchProvincialLog(from?: string, to?: string): Promise<ProvincialLogRow[]> {
  const res = await apiFetch(`/api/v1/reports/provincial-log${reportQuery({ from, to })}`);
  return res.json();
}

export async function retryFbrPosting(billingId: string): Promise<void> {
  await apiFetch(`/api/v1/billings/${billingId}/retry-fbr`, { method: "POST" });
}

export async function retryCreditFbrPosting(billingId: string): Promise<void> {
  await apiFetch(`/api/v1/billings/${billingId}/credit-note/retry-fbr`, { method: "POST" });
}

export async function retryPraPosting(billingId: string): Promise<void> {
  await apiFetch(`/api/v1/billings/${billingId}/retry-pra`, { method: "POST" });
}

export async function retryCreditPraPosting(billingId: string): Promise<void> {
  await apiFetch(`/api/v1/billings/${billingId}/credit-note/retry-pra`, { method: "POST" });
}