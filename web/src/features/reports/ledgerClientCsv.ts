import type { BillingLedgerRow } from "./api";

const FBR_LABEL: Record<number, string> = {
  0: "Not required",
  1: "Pending",
  2: "Posted",
  3: "Failed",
};

function escapeCsv(value: string): string {
  if (/[",\n\r]/.test(value)) return `"${value.replace(/"/g, '""')}"`;
  return value;
}

function praInvoiceStatus(row: BillingLedgerRow): string {
  if (row.taxAmount <= 0) return "Not applicable";
  if (row.invoicePraFailed == null) return "Pending";
  return row.invoicePraFailed ? "Failed" : "Posted";
}

function praCreditStatus(row: BillingLedgerRow): string {
  if (!row.creditNotePraApplicable) return "Not applicable";
  if (row.creditNotePraFailed == null) return "Pending";
  return row.creditNotePraFailed ? "Failed" : "Posted";
}

export function downloadBillingLedgerRowsCsv(rows: BillingLedgerRow[], fileName: string): void {
  const headers = [
    "InvoiceDate",
    "InvoiceNumber",
    "OutletName",
    "PatientName",
    "MrNumber",
    "GrandTotal",
    "FiscalStatus",
    "FbrIrn",
    "CreditNoteCount",
    "TotalCreditedGrandTotal",
    "PraInvoiceStatus",
    "PraCreditStatus",
    "CreditNoteFiscalStatus",
  ];

  const lines = rows.map((r) =>
    [
      r.invoiceDate,
      escapeCsv(r.invoiceNumber),
      escapeCsv(r.outletName),
      escapeCsv(r.patientName),
      escapeCsv(r.mrNumber),
      r.grandTotal.toFixed(2),
      escapeCsv(FBR_LABEL[r.fiscalStatus] ?? String(r.fiscalStatus)),
      escapeCsv(r.fbrIrn ?? ""),
      String(r.creditNoteCount),
      r.totalCreditedGrandTotal.toFixed(2),
      escapeCsv(praInvoiceStatus(r)),
      escapeCsv(praCreditStatus(r)),
      escapeCsv(
        r.latestCreditNoteFiscalStatus == null
          ? ""
          : (FBR_LABEL[r.latestCreditNoteFiscalStatus] ?? String(r.latestCreditNoteFiscalStatus)),
      ),
    ].join(","),
  );

  const csv = [headers.join(","), ...lines].join("\r\n");
  const blob = new Blob([csv], { type: "text/csv;charset=utf-8" });
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = fileName;
  anchor.click();
  URL.revokeObjectURL(url);
}