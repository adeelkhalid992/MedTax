import { useEffect, useMemo, useState } from "react";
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
    <section
      style={{
        marginBottom: 20,
        padding: 16,
        borderRadius: 8,
        border: "1px solid #e0e0e0",
        background: "#fafafa",
      }}
    >
      <header style={{ display: "flex", justifyContent: "space-between", alignItems: "baseline", gap: 8, flexWrap: "wrap" }}>
        <h2 style={{ margin: 0, fontSize: 16 }}>Recent invoices (7 days)</h2>
        <span style={{ fontSize: 12, color: "#666" }}>
          {range.from} → {range.to}
          {outletId ? " · selected outlet" : " · all outlets"}
        </span>
      </header>
      {error && <p style={{ color: "crimson", fontSize: 13 }}>{error}</p>}
      {!error && rows.length === 0 && (
        <p style={{ margin: "12px 0 0", fontSize: 13, color: "#666" }}>No invoices in this period.</p>
      )}
      {rows.length > 0 && (
        <table style={{ width: "100%", marginTop: 12, borderCollapse: "collapse", fontSize: 14 }}>
          <thead>
            <tr style={{ borderBottom: "1px solid #ddd", textAlign: "left" }}>
              <th>Invoice</th>
              <th>Date</th>
              <th>Patient</th>
              <th>Outlet</th>
              <th align="right">Total</th>
              <th>FBR</th>
              <th>Credits</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {rows.map((row) => (
              <tr key={row.id} style={{ borderBottom: "1px solid #eee" }}>
                <td style={{ padding: "6px 0" }}>{row.invoiceNumber}</td>
                <td>{row.invoiceDate}</td>
                <td>
                  {row.patientName} ({row.mrNumber})
                </td>
                <td>{row.outletName}</td>
                <td align="right">Rs {row.grandTotal.toFixed(2)}</td>
                <td>{FISCAL_LABEL[row.fiscalStatus] ?? row.fiscalStatus}</td>
                <td>
                  {row.creditNoteCount === 0
                    ? "—"
                    : `${row.creditNoteCount}${row.canIssueMoreCredit ? " · partial" : ""}`}
                </td>
                <td align="right" style={{ display: "flex", gap: 6, justifyContent: "flex-end", flexWrap: "wrap" }}>
                  {onBillPatient && (
                    <button
                      type="button"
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
                    </button>
                  )}
                  <button type="button" onClick={() => onOpenInvoice(row.id)}>
                    Open
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </section>
  );
}