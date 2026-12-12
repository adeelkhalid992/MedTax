import { useEffect, useMemo, useState } from "react";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { fbrStatusVariant } from "@/lib/fiscalStatus";
import { getPatient, type Patient } from "@/features/patients/api";
import { fetchBillingLedger, type BillingLedgerRow } from "@/features/reports/api";

const FISCAL_LABEL: Record<number, string> = {
  0: "Not required",
  1: "Pending",
  2: "Posted",
  3: "Failed",
};

type Props = {
  outletId: string;
  refreshToken?: number;
  onOpenInvoice: (billingId: string) => void;
  onBillPatient?: (patient: Patient) => void;
};

function lastSevenDaysRange() {
  const to = new Date();
  const from = new Date();
  from.setDate(from.getDate() - 7);
  return {
    from: from.toISOString().slice(0, 10),
    to: to.toISOString().slice(0, 10),
  };
}

export function RecentInvoicesPanel({ outletId, refreshToken = 0, onOpenInvoice, onBillPatient }: Props) {
  const [rows, setRows] = useState<BillingLedgerRow[]>([]);
  const [error, setError] = useState("");
  const [billingPatientId, setBillingPatientId] = useState<string | null>(null);

  const range = useMemo(() => lastSevenDaysRange(), []);

  useEffect(() => {
    void fetchBillingLedger({
      ...range,
      outletId: outletId || undefined,
    })
      .then((list) => {
        const sorted = [...list].sort((a, b) => b.invoiceDate.localeCompare(a.invoiceDate));
        setRows(sorted.slice(0, 12));
        setError("");
      })
      .catch(() => {
        setRows([]);
        setError("Could not load recent invoices");
      });
  }, [outletId, range, refreshToken]);

  return (
    <Card>
      <CardHeader className="pb-2">
        <CardTitle className="text-base">Recent invoices (7 days)</CardTitle>
        <CardDescription>
          {range.from} → {range.to}
          {outletId ? " · selected outlet" : " · all outlets"}
        </CardDescription>
      </CardHeader>
      <CardContent>
        {error ? <p className="text-sm text-destructive">{error}</p> : null}
        {!error && rows.length === 0 ? (
          <p className="text-sm text-muted-foreground">No invoices in this period.</p>
        ) : null}
        {rows.length > 0 ? (
          <div className="overflow-x-auto">
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>Invoice</TableHead>
                  <TableHead>Date</TableHead>
                  <TableHead>Patient</TableHead>
                  <TableHead>Outlet</TableHead>
                  <TableHead className="text-right">Total</TableHead>
                  <TableHead>FBR</TableHead>
                  <TableHead>Credits</TableHead>
                  <TableHead className="text-right">Actions</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {rows.map((row) => (
                  <TableRow key={row.id}>
                    <TableCell className="font-mono text-xs">{row.invoiceNumber}</TableCell>
                    <TableCell>{row.invoiceDate}</TableCell>
                    <TableCell>
                      {row.patientName}{" "}
                      <span className="text-muted-foreground">({row.mrNumber})</span>
                    </TableCell>
                    <TableCell>{row.outletName}</TableCell>
                    <TableCell className="text-right">Rs {row.grandTotal.toFixed(2)}</TableCell>
                    <TableCell>
                      <Badge variant={fbrStatusVariant(row.fiscalStatus)}>
                        {FISCAL_LABEL[row.fiscalStatus] ?? row.fiscalStatus}
                      </Badge>
                    </TableCell>
                    <TableCell className="text-sm text-muted-foreground">
                      {row.creditNoteCount === 0
                        ? "—"
                        : `${row.creditNoteCount}${row.canIssueMoreCredit ? " · partial" : ""}`}
                    </TableCell>
                    <TableCell className="text-right">
                      <div className="flex justify-end gap-1">
                        {onBillPatient ? (
                          <Button
                            type="button"
                            size="sm"
                            variant="ghost"
                            disabled={billingPatientId === row.patientId}
                            onClick={() => {
                              setBillingPatientId(row.patientId);
                              void getPatient(row.patientId)
                                .then((p) => onBillPatient(p))
                                .catch(() => setError("Could not load patient for billing"))
                                .finally(() => setBillingPatientId(null));
                            }}
                          >
                            {billingPatientId === row.patientId ? "…" : "Bill"}
                          </Button>
                        ) : null}
                        <Button type="button" size="sm" variant="outline" onClick={() => onOpenInvoice(row.id)}>
                          Open
                        </Button>
                      </div>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </div>
        ) : null}
      </CardContent>
    </Card>
  );
}