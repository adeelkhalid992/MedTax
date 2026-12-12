import type { BillingLedgerRow } from "@/features/reports/api";
import type { ReportsNavigation } from "@/features/reports/reportsNavigation";
import type { DailyRevenuePoint } from "../dashboardLedger";
import type { InvoiceTableFilter } from "../dashboardLedger";
import { formatMoney } from "../utils/formatMoney";
import { DailyRevenueChart } from "./DailyRevenueChart";
import { DashboardInvoiceTable } from "./DashboardInvoiceTable";
import { DashboardSectionCard } from "./DashboardSectionCard";
import { ReceiptText } from "lucide-react";

type Props = {
  asOfDate: string;
  provincialTax: number;
  fiscalPosted: number;
  provincialPosted: number;
  openFailures: number;
  dailyRevenue: DailyRevenuePoint[];
  maxDaily: number;
  visibleLedger: BillingLedgerRow[];
  tableFilter: InvoiceTableFilter;
  onTableFilterChange: (f: InvoiceTableFilter) => void;
  reportRange: Omit<ReportsNavigation, "nonce" | "reportsTab">;
  onOpenReports?: (nav: Omit<ReportsNavigation, "nonce">) => void;
};

export function DashboardInvoicesSection({
  asOfDate,
  provincialTax,
  fiscalPosted,
  provincialPosted,
  openFailures,
  dailyRevenue,
  maxDaily,
  visibleLedger,
  tableFilter,
  onTableFilterChange,
  reportRange,
  onOpenReports,
}: Props) {
  return (
    <DashboardSectionCard
      title="Invoices and compliance"
      description={`Updated ${asOfDate} UTC`}
      icon={<ReceiptText className="h-4 w-4" />}
      accent="primary"
      contentClassName="space-y-6"
    >
        <div className="grid gap-4 lg:grid-cols-[1.4fr_1fr]">
          <DailyRevenueChart points={dailyRevenue} maxDaily={maxDaily} />
          <div className="rounded-2xl border bg-gradient-to-b from-muted/20 to-transparent p-4">
            <p className="text-sm font-medium">This period</p>
            <div className="mt-4 space-y-4">
              <div>
                <p className="text-xs font-medium text-muted-foreground">Tax collected (PRA)</p>
                <p className="text-2xl font-semibold tracking-tight">{formatMoney(provincialTax)}</p>
              </div>
              <div className="grid grid-cols-2 gap-3 text-sm">
                <div>
                  <p className="text-xs font-medium text-muted-foreground">Posted to FBR / PRA</p>
                  <p className="font-semibold">
                    {fiscalPosted} / {provincialPosted}
                  </p>
                </div>
                <div>
                  <p className="text-xs font-medium text-muted-foreground">Open failures</p>
                  <p className="font-semibold">{openFailures}</p>
                </div>
              </div>
            </div>
          </div>
        </div>

        <DashboardInvoiceTable
          rows={visibleLedger}
          tableFilter={tableFilter}
          onTableFilterChange={onTableFilterChange}
          reportRange={reportRange}
          onOpenReports={onOpenReports}
        />
    </DashboardSectionCard>
  );
}