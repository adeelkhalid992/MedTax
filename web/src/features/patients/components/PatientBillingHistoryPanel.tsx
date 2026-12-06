import { useEffect, useState } from "react";
import { InvoiceDetailModal } from "@/features/billing/components/InvoiceDetailModal";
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
      <section
        style={{
          marginTop: 16,
          padding: 16,
          borderRadius: 8,
          border: "1px solid #d0e0f0",
          background: "#f8fbff",
        }}
      >
        <header style={{ display: "flex", justifyContent: "space-between", alignItems: "start", gap: 12, flexWrap: "wrap" }}>
          <div>
            <h3 style={{ margin: 0, fontSize: 16 }}>Billing history</h3>
            <p style={{ margin: "4px 0 0", fontSize: 13, color: "#555" }}>
              {patient.name} ({patient.mrNumber})
            </p>
          </div>
          <div style={{ display: "flex", gap: 8, flexWrap: "wrap" }}>
            {onBillPatient && (
              <button type="button" onClick={() => onBillPatient(patient)}>
                Bill again
              </button>
            )}
            <button type="button" onClick={onClose}>
              Close
            </button>
          </div>
        </header>
        {error && <p style={{ color: "crimson", fontSize: 13 }}>{error}</p>}
        {!error && rows.length === 0 && (
          <p style={{ margin: "12px 0 0", fontSize: 13, color: "#666" }}>No invoices for this patient yet.</p>
        )}
        {rows.length > 0 && (
          <table style={{ width: "100%", marginTop: 12, borderCollapse: "collapse", fontSize: 14 }}>
            <thead>
              <tr style={{ borderBottom: "1px solid #ccc", textAlign: "left" }}>
                <th>Date</th>
                <th>Invoice</th>
                <th align="right">Total</th>
                <th>FBR</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {rows.map((row) => (
                <tr key={row.id} style={{ borderBottom: "1px solid #eee" }}>
                  <td style={{ padding: "6px 0" }}>{row.invoiceDate}</td>
                  <td>{row.invoiceNumber}</td>
                  <td align="right">Rs {row.grandTotal.toFixed(2)}</td>
                  <td>{FBR_LABEL[row.fiscalStatus] ?? row.fiscalStatus}</td>
                  <td align="right">
                    <button type="button" onClick={() => setViewBillingId(row.id)}>
                      Open
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </section>
      {viewBillingId && (
        <InvoiceDetailModal billingId={viewBillingId} onClose={() => setViewBillingId(null)} />
      )}
    </>
  );
}