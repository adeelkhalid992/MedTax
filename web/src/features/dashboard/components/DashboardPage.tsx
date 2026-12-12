import { AlertCircle } from "lucide-react";
import { DashboardSkeleton } from "@/components/skeletons/DashboardSkeleton";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import type { ReportsNavigation } from "@/features/reports/reportsNavigation";
import { useDashboardPage } from "../hooks/useDashboardPage";
import { DashboardAttentionBanner } from "./DashboardAttentionBanner";
import { DashboardComplianceCard } from "./DashboardComplianceCard";
import { DashboardFilters } from "./DashboardFilters";
import { DashboardHeader } from "./DashboardHeader";
import { DashboardInvoicesSection } from "./DashboardInvoicesSection";
import { DashboardKpiRow } from "./DashboardKpiRow";
import { DashboardNeedsAttentionCard } from "./DashboardNeedsAttentionCard";
import { DashboardOperationalAlerts } from "./DashboardOperationalAlerts";
import { DashboardOutletRevenueSection } from "./DashboardOutletRevenueSection";

type Props = {
  onOpenReports?: (nav: Omit<ReportsNavigation, "nonce">) => void;
  onOpenSettings?: (focus?: "fbr") => void;
  onNavigateBilling?: () => void;
  onNavigatePatients?: () => void;
};

export function DashboardPage({
  onOpenReports,
  onOpenSettings,
  onNavigateBilling,
  onNavigatePatients,
}: Props) {
  const {
    admin,
    data,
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
    loadDashboard,
    reportRange,
    dailyRevenue,
    maxDaily,
    visibleLedger,
    attentionItems,
    handleRetryFbr,
    handleRetryPra,
    retryingId,
    derived,
  } = useDashboardPage({ onOpenReports, onOpenSettings });

  if (loading && !data) return <DashboardSkeleton />;
  if (error) {
    return (
      <Alert variant="destructive">
        <AlertCircle className="h-4 w-4" />
        <AlertTitle>Dashboard unavailable</AlertTitle>
        <AlertDescription>{error}</AlertDescription>
      </Alert>
    );
  }
  if (!data || !derived) return null;

  return (
    <div className="-mt-2 space-y-8 pb-10">
      <DashboardHeader
        asOfDate={data.asOfDate}
        periodLabel={derived.periodLabel}
        onNavigatePatients={onNavigatePatients}
        onNavigateBilling={onNavigateBilling}
      />

      <DashboardAttentionBanner attentionCount={derived.attentionCount} />

      <div className="grid gap-6 xl:grid-cols-[1fr_420px]">
        <aside className="space-y-6 xl:col-start-2 xl:row-start-1 xl:self-start xl:sticky xl:top-6">
          <DashboardOperationalAlerts
            data={data}
            workerHealth={workerHealth}
            showWorkerAlert={derived.showWorkerAlert}
            fbrAlertText={derived.fbrAlertText}
            admin={admin}
            onOpenSettings={onOpenSettings}
          />

          <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-1">
            <DashboardNeedsAttentionCard
              data={data}
              attentionItems={attentionItems}
              retryingId={retryingId}
              workerHealth={workerHealth}
              reportRange={reportRange}
              onRetryFbr={(row) => void handleRetryFbr(row)}
              onRetryPra={(row) => void handleRetryPra(row)}
              onOpenReports={onOpenReports}
            />
            <DashboardComplianceCard
              fiscalPosted={data.fiscalPostedLast30Days}
              fiscalDenom={derived.fbrDenom}
              provincialPosted={data.provincialPostedLast30Days}
              provincialDenom={derived.praDenom}
              provincialTax={data.provincialTaxLast30Days}
            />
          </div>
        </aside>

        <main className="space-y-6 xl:col-start-1 xl:row-start-1">
          <DashboardKpiRow cards={derived.statCards} />

          <DashboardFilters
            dateFrom={dateFrom}
            dateTo={dateTo}
            onDateFromChange={setDateFrom}
            onDateToChange={setDateTo}
            outletId={outletId}
            onOutletChange={setOutletId}
            outlets={outlets}
            onApply={loadDashboard}
          />

          <DashboardInvoicesSection
            asOfDate={data.asOfDate}
            provincialTax={data.provincialTaxLast30Days}
            fiscalPosted={data.fiscalPostedLast30Days}
            provincialPosted={data.provincialPostedLast30Days}
            openFailures={derived.openFailures}
            dailyRevenue={dailyRevenue}
            maxDaily={maxDaily}
            visibleLedger={visibleLedger}
            tableFilter={tableFilter}
            onTableFilterChange={setTableFilter}
            reportRange={reportRange}
            onOpenReports={onOpenReports}
          />

          <DashboardOutletRevenueSection
            periodLabel={derived.periodLabel}
            rows={data.outletRevenueLast30Days}
          />
        </main>
      </div>
    </div>
  );
}