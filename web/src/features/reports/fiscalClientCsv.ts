type FiscalLogRow = {
  invoiceNumber: string;
  success: boolean;
  irn?: string | null;
  errorMessage?: string | null;
};

function escapeCsv(value: string): string {
  if (/[",\n\r]/.test(value)) return `"${value.replace(/"/g, '""')}"`;
  return value;
}

export function downloadFiscalLogRowsCsv(rows: FiscalLogRow[], fileName: string): void {
  const headers = ["InvoiceNumber", "Success", "Irn", "ErrorMessage"];
  const lines = rows.map((r) =>
    [
      escapeCsv(r.invoiceNumber),
      r.success ? "true" : "false",
      escapeCsv(r.irn ?? ""),
      escapeCsv(r.errorMessage ?? ""),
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