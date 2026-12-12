import { useMemo, useState } from "react";
import { Button } from "@/components/ui/button";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import type { OutletRevenuePoint } from "../api";
import { formatMoney } from "../utils/formatMoney";
import { DashboardSectionCard } from "./DashboardSectionCard";
import { Store } from "lucide-react";

type Props = {
  periodLabel: string;
  rows: OutletRevenuePoint[];
};

export function DashboardOutletRevenueSection({ periodLabel, rows }: Props) {
  const [open, setOpen] = useState(false);
  const totals = useMemo(() => {
    const invoiceCount = rows.reduce((acc, r) => acc + r.invoiceCount, 0);
    const total = rows.reduce((acc, r) => acc + r.grandTotal, 0);
    return { invoiceCount, total };
  }, [rows]);

  return (
    <DashboardSectionCard
      title="Revenue by outlet"
      description={`${periodLabel} · ${totals.invoiceCount} invoice(s) · ${formatMoney(totals.total)}`}
      icon={<Store className="h-4 w-4" />}
      accent="info"
      action={
        <Button type="button" size="sm" variant="outline" onClick={() => setOpen((v) => !v)}>
          {open ? "Hide" : "Show"}
        </Button>
      }
      contentClassName={open ? "space-y-0" : undefined}
    >
      {open ? (
        <div className="overflow-x-auto rounded-xl border">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Outlet</TableHead>
                <TableHead className="text-right">Invoices</TableHead>
                <TableHead className="text-right">Total</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {rows.map((row) => (
                <TableRow key={row.outletName}>
                  <TableCell className="text-sm">{row.outletName}</TableCell>
                  <TableCell className="text-right text-sm">{row.invoiceCount}</TableCell>
                  <TableCell className="text-right text-sm">{formatMoney(row.grandTotal)}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </div>
      ) : (
        <p className="text-sm text-muted-foreground">
          Outlet breakdown is hidden by default to keep the dashboard focused.
        </p>
      )}
    </DashboardSectionCard>
  );
}