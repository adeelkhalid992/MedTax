import { useEffect, useState } from "react";
import { InvoiceDetailModal } from "@/features/billing/components/InvoiceDetailModal";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { fbrStatusVariant } from "@/lib/fiscalStatus";
import { fetchPatientBillings, type Patient, type PatientBillingSummary } from "../api";

const FBR_LABEL: Record<number, string> = {
  0: "Not required",
  1: "Pending",
  2: "Posted",
  3: "Failed",
};

type Props = {
  patient: Patient;
  onClose: () => void;
  onBillPatient?: (patient: Patient) => void;
};

export function PatientBillingHistoryPanel({ patient, onClose, onBillPatient }: Props) {
  const [rows, setRows] = useState<PatientBillingSummary[]>([]);
  const [error, setError] = useState("");
  const [viewBillingId, setViewBillingId] = useState<string | null>(null);

  useEffect(() => {
    void fetchPatientBillings(patient.id, 25)
      .then((list) => {
        setRows(list);
        setError("");
      })
      .catch(() => {
        setRows([]);
        setError("Could not load billing history");
      });
  }, [patient.id]);

  return (
    <>
      <Sheet open onOpenChange={(open) => !open && onClose()}>
        <SheetContent side="right" className="flex w-full flex-col sm:max-w-lg">
          <SheetHeader>
            <SheetTitle>Billing history</SheetTitle>
            <SheetDescription>
              {patient.name} ({patient.mrNumber})
            </SheetDescription>
          </SheetHeader>
          <div className="flex flex-1 flex-col gap-4 overflow-y-auto px-4 pb-4">
            <div className="flex flex-wrap gap-2">
              {onBillPatient ? (
                <Button type="button" size="sm" onClick={() => onBillPatient(patient)}>
                  Bill again
                </Button>
              ) : null}
              <Button type="button" size="sm" variant="outline" onClick={onClose}>
                Close
              </Button>
            </div>
            {error ? <p className="text-sm text-destructive">{error}</p> : null}
            {!error && rows.length === 0 ? (
              <p className="text-sm text-muted-foreground">No invoices for this patient yet.</p>
            ) : null}
            {rows.length > 0 ? (
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>Date</TableHead>
                    <TableHead>Invoice</TableHead>
                    <TableHead className="text-right">Total</TableHead>
                    <TableHead>FBR</TableHead>
                    <TableHead className="text-right" />
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {rows.map((row) => (
                    <TableRow key={row.id}>
                      <TableCell>{row.invoiceDate}</TableCell>
                      <TableCell className="font-mono text-xs">{row.invoiceNumber}</TableCell>
                      <TableCell className="text-right">Rs {row.grandTotal.toFixed(2)}</TableCell>
                      <TableCell>
                        <Badge variant={fbrStatusVariant(row.fiscalStatus)}>
                          {FBR_LABEL[row.fiscalStatus] ?? row.fiscalStatus}
                        </Badge>
                      </TableCell>
                      <TableCell className="text-right">
                        <Button type="button" size="sm" variant="ghost" onClick={() => setViewBillingId(row.id)}>
                          Open
                        </Button>
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            ) : null}
          </div>
        </SheetContent>
      </Sheet>
      {viewBillingId ? (
        <InvoiceDetailModal billingId={viewBillingId} onClose={() => setViewBillingId(null)} />
      ) : null}
    </>
  );
}