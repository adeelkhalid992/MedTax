import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import type { BillingLedgerRow } from "@/features/reports/api";
import type { ReportsNavigation } from "@/features/reports/reportsNavigation";
import { fbrStatusVariant, praLedgerBadgeVariant } from "@/lib/fiscalStatus";
import { cn } from "@/lib/utils";
import { FBR_STATUS_LABEL, praStatusLabel, type InvoiceTableFilter } from "../dashboardLedger";
import { formatMoney } from "../utils/formatMoney";

const FILTER_PILLS: { id: InvoiceTableFilter; label: string }[] = [
  { id: "all", label: "All" },
  { id: "needs-action", label: "Needs action" },
  { id: "failed", label: "Failed" },
];

type Props = {
  rows: BillingLedgerRow[];
  tableFilter: InvoiceTableFilter;
  onTableFilterChange: (f: InvoiceTableFilter) => void;
  reportRange: Omit<ReportsNavigation, "nonce" | "reportsTab">;
  onOpenReports?: (nav: Omit<ReportsNavigation, "nonce">) => void;
};

export function DashboardInvoiceTable({
  rows,
  tableFilter,
  onTableFilterChange,
  reportRange,
  onOpenReports,
}: Props) {
  return (
    <>
      <div className="flex flex-wrap items-center gap-3">
        <div className="flex flex-wrap items-center gap-1 rounded-full border bg-muted/25 p-1">
          {FILTER_PILLS.map((pill) => {
            const active = tableFilter === pill.id;
            return (
              <Button
                key={pill.id}
                type="button"
                size="sm"
                variant={active ? "secondary" : "ghost"}
                className={cn(
                  "h-8 rounded-full px-3",
                  active ? "pointer-events-none" : "hover:bg-background",
                )}
                onClick={() => onTableFilterChange(pill.id)}
              >
                {pill.label}
              </Button>
            );
          })}
        </div>
        {onOpenReports ? (
          <Button
            type="button"
            size="sm"
            variant="ghost"
            className="ml-auto"
            onClick={() =>
              onOpenReports({
                ...reportRange,
                reportsTab: "ledger",
                scrollTo: "ledger",
              })
            }
          >
            Open full ledger
          </Button>
        ) : null}
      </div>

      <div className="overflow-x-auto rounded-xl border bg-card">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Invoice</TableHead>
              <TableHead>Patient</TableHead>
              <TableHead>Outlet</TableHead>
              <TableHead className="text-right">Amount</TableHead>
              <TableHead>FBR</TableHead>
              <TableHead>PRA</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {rows.length === 0 ? (
              <TableRow>
                <TableCell colSpan={6} className="text-muted-foreground">
                  No invoices match this filter.
                </TableCell>
              </TableRow>
            ) : (
              rows.map((row) => (
                <TableRow key={row.id}>
                  <TableCell className="font-mono text-xs">{row.invoiceNumber}</TableCell>
                  <TableCell className="text-sm">{row.patientName}</TableCell>
                  <TableCell className="text-sm">{row.outletName}</TableCell>
                  <TableCell className="text-right text-sm">{formatMoney(row.grandTotal)}</TableCell>
                  <TableCell>
                    <Badge variant={fbrStatusVariant(row.fiscalStatus)}>
                      {FBR_STATUS_LABEL[row.fiscalStatus] ?? row.fiscalStatus}
                    </Badge>
                  </TableCell>
                  <TableCell>
                    <Badge
                      variant={praLedgerBadgeVariant(
                        row.invoicePraFailed == null && row.taxAmount > 0,
                        row.invoicePraFailed ?? null,
                        row.taxAmount > 0,
                      )}
                    >
                      {praStatusLabel(row)}
                    </Badge>
                  </TableCell>
                </TableRow>
              ))
            )}
          </TableBody>
        </Table>
      </div>
    </>
  );
}