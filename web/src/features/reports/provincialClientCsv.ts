import type { ProvincialLogRow } from "./api";

function escapeCsv(value: string): string {
  if (/[",\n\r]/.test(value)) return `"${value.replace(/"/g, '""')}"`;
  return value;
}

export function downloadProvincialLogRowsCsv(rows: ProvincialLogRow[], fileName: string): void {
  const headers = ["InvoiceNumber", "Rail", "Success", "ReferenceNo", "ErrorMessage"];
  const lines = rows.map((r) =>
    [
      escapeCsv(r.invoiceNumber),
      escapeCsv(r.rail),
      r.success ? "true" : "false",
      escapeCsv(r.referenceNo ?? ""),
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