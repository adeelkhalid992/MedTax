import { useCallback, useEffect, useMemo, useState } from "react";
import { toast } from "sonner";
import { fetchTenantOutlets, type TenantOutlet } from "@/features/outlets/api";
import {
  fetchBillingLedger,
  retryFbrPosting,
  retryPraPosting,
  type BillingLedgerRow,
} from "@/features/reports/api";
import { isTenantAdmin } from "@/lib/api";
import { addDaysIso, todayInPakistan } from "@/lib/businessCalendar";
import type { ReportsNavigation } from "@/features/reports/reportsNavigation";
import {
  buildDailyRevenueSeries,
  filterLedgerRows,
  type InvoiceTableFilter,
} from "../dashboardLedger";
import { fetchDashboard, fetchWorkerHealth, type DashboardSummary, type WorkerHealth } from "../api";
import { buildAttentionItems } from "../utils/buildAttentionItems";
import { formatMoney } from "../utils/formatMoney";

export type DashboardPageCallbacks = {
  onOpenReports?: (nav: Omit<ReportsNavigation, "nonce">) => void;
  onOpenSettings?: (focus?: "fbr") => void;
};

export function useDashboardPage(_callbacks: DashboardPageCallbacks) {
  const admin = isTenantAdmin();
  const [data, setData] = useState<DashboardSummary | null>(null);
  const [ledger, setLedger] = useState<BillingLedgerRow[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [dateFrom, setDateFrom] = useState(() => addDaysIso(todayInPakistan(), -30));
  const [dateTo, setDateTo] = useState(() => todayInPakistan());
  const [outlets, setOutlets] = useState<TenantOutlet[]>([]);
  const [outletId, setOutletId] = useState("");
  const [workerHealth, setWorkerHealth] = useState<WorkerHealth | null>(null);
  const [tableFilter, setTableFilter] = useState<InvoiceTableFilter>("all");
  const [retryingId, setRetryingId] = useState<string | null>(null);

  const loadDashboard = useCallback(() => {
    setError("");
    setLoading(true);
    const range = {
      from: dateFrom || undefined,
      to: dateTo || undefined,
      outletId: outletId || undefined,
    };
    void fetchWorkerHealth()
      .then(setWorkerHealth)
      .catch(() => setWorkerHealth(null));
    void Promise.all([fetchDashboard(range), fetchBillingLedger(range)])
      .then(([summary, ledgerRows]) => {
        setData(summary);
        const sorted = [...ledgerRows].sort((a, b) =>
          (b.invoiceDate ?? "").localeCompare(a.invoiceDate ?? ""),
        );
        setLedger(sorted);
      })
      .catch(() => setError("Could not load dashboard"))
      .finally(() => setLoading(false));
  }, [dateFrom, dateTo, outletId]);

  useEffect(() => {
    void fetchTenantOutlets()
      .then(setOutlets)
      .catch(() => setOutlets([]));
  }, []);

  useEffect(() => {
    loadDashboard();
  }, [loadDashboard]);

  const reportRange = useMemo(
    () => ({
      from: dateFrom || undefined,
      to: dateTo || undefined,
      outletId: outletId || undefined,
    }),
    [dateFrom, dateTo, outletId],
  );

  const endDateForChart = dateTo || data?.asOfDate?.slice(0, 10) || todayInPakistan();

  const dailyRevenue = useMemo(
    () => buildDailyRevenueSeries(ledger, endDateForChart),
    [ledger, endDateForChart],
  );

  const maxDaily = useMemo(() => Math.max(1, ...dailyRevenue.map((d) => d.total)), [dailyRevenue]);

  const visibleLedger = useMemo(
    () => filterLedgerRows(ledger, tableFilter).slice(0, 12),
    [ledger, tableFilter],
  );

  const attentionItems = useMemo(() => buildAttentionItems(ledger), [ledger]);

  const handleRetryFbr = useCallback(
    async (row: BillingLedgerRow) => {
      setRetryingId(row.id);
      try {
        await retryFbrPosting(row.id);
        toast.success("FBR retry queued", { description: row.invoiceNumber });
        loadDashboard();
      } catch {
        toast.error("Could not queue FBR retry");
      } finally {
        setRetryingId(null);
      }
    },
    [loadDashboard],
  );

  const handleRetryPra = useCallback(
    async (row: BillingLedgerRow) => {
      setRetryingId(row.id);
      try {
        await retryPraPosting(row.id);
        toast.success("PRA retry queued", { description: row.invoiceNumber });
        loadDashboard();
      } catch {
        toast.error("Could not queue PRA retry");
      } finally {
        setRetryingId(null);
      }
    },
    [loadDashboard],
  );

  const derived = useMemo(() => {
    if (!data) return null;
    const periodLabel = `${data.periodFrom} → ${data.periodTo}`;
    const fbrAlertText =
      data.fbrTokenAlert === "expired"
        ? "FBR bearer token has expired — renew in Settings"
        : data.fbrTokenAlert === "expiring_soon"
          ? `FBR token expires ${data.fbrActiveTokenExpiresAt ?? "soon"} — renew in Settings`
          : data.fbrTokenAlert === "missing_expiry"
            ? "Set FBR token expiry date in Settings"
            : null;

    const attentionCount =
      data.fiscalFailedCount +
      data.provincialFailedLast30Days +
      (data.outboxPendingCount > 0 ? 1 : 0) +
      (data.fiscalPendingCount > 0 ? 1 : 0);

    const fbrDenom =
      data.fiscalPostedLast30Days + data.fiscalPendingCount + data.fiscalFailedCount;
    const praDenom = data.provincialPostedLast30Days + data.provincialFailedLast30Days;
    const openFailures = data.fiscalFailedCount + data.provincialFailedLast30Days;

    const workerStale =
      workerHealth != null && (!workerHealth.reachable || workerHealth.status !== "healthy");
    const showWorkerAlert =
      workerStale && (data.outboxPendingCount > 0 || data.fiscalPendingCount > 0);

    const statCards = [
      { label: "Invoices today", value: String(data.todayInvoiceCount) },
      { label: "Revenue today", value: formatMoney(data.todayGrandTotal) },
      { label: "PRA tax (period)", value: formatMoney(data.provincialTaxLast30Days) },
      { label: "Outbox pending", value: String(data.outboxPendingCount) },
    ];

    return {
      periodLabel,
      fbrAlertText,
      attentionCount,
      fbrDenom,
      praDenom,
      openFailures,
      showWorkerAlert,
      workerStale,
      statCards,
    };
  }, [data, workerHealth]);

  return {
    admin,
    data,
    ledger,
    loading,
    error,
    dateFrom,
    dateTo,
    setDateFrom,
    setDateTo,
    outlets,
    outletId,
    setOutletId,
    workerHealth,
    tableFilter,
    setTableFilter,
    retryingId,
    loadDashboard,
    reportRange,
    dailyRevenue,
    maxDaily,
    visibleLedger,
    attentionItems,
    handleRetryFbr,
    handleRetryPra,
    derived,
  };
}