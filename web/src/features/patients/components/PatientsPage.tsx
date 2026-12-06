import { useCallback, useEffect, useState } from "react";
import { fetchRecentPatients, searchPatients, type Patient } from "../api";
import { PatientBillingHistoryPanel } from "./PatientBillingHistoryPanel";
import { PatientRegisterForm } from "./PatientRegisterForm";

type Props = {
  onBillPatient?: (patient: Patient) => void;
};

export function PatientsPage({ onBillPatient }: Props) {
  const [query, setQuery] = useState("");
  const [results, setResults] = useState<Patient[]>([]);
  const [recent, setRecent] = useState<Patient[]>([]);
  const [error, setError] = useState("");
  const [refreshToken, setRefreshToken] = useState(0);
  const [historyPatient, setHistoryPatient] = useState<Patient | null>(null);

  const loadRecent = useCallback(() => {
    void fetchRecentPatients(20)
      .then(setRecent)
      .catch(() => setRecent([]));
  }, []);

  useEffect(() => {
    loadRecent();
  }, [loadRecent, refreshToken]);

  useEffect(() => {
    if (query.trim().length < 2) {
      setResults([]);
      return;
    }
    const handle = window.setTimeout(() => {
      void searchPatients(query)
        .then((list) => {
          setResults(list);
          setError("");
        })
        .catch(() => {
          setResults([]);
          setError("Search failed");
        });
    }, 300);
    return () => window.clearTimeout(handle);
  }, [query]);

  const rows = query.trim().length >= 2 ? results : recent;
  const title = query.trim().length >= 2 ? "Search results" : "Recent patients";

  return (
    <div style={{ display: "grid", gap: 24, maxWidth: 720 }}>
      <section style={{ display: "grid", gap: 12 }}>
        <h2 style={{ margin: 0 }}>Find patients</h2>
        <input
          type="search"
          placeholder="Name or MR number (min 2 characters)"
          value={query}
          onChange={(e) => setQuery(e.target.value)}
          style={{ maxWidth: 400 }}
        />
        {error && <p style={{ color: "crimson", margin: 0 }}>{error}</p>}
        <table style={{ width: "100%", borderCollapse: "collapse", fontSize: 14 }}>
          <caption style={{ textAlign: "left", marginBottom: 8, fontWeight: 600 }}>{title}</caption>
          <thead>
            <tr style={{ borderBottom: "1px solid #ddd" }}>
              <th align="left">MR#</th>
              <th align="left">Name</th>
              <th align="left">Province</th>
              <th align="right">Actions</th>
            </tr>
          </thead>
          <tbody>
            {rows.length === 0 && (
              <tr>
                <td colSpan={4} style={{ padding: "8px 0", color: "#666" }}>
                  {query.trim().length >= 2 ? "No matches." : "No patients yet — register below."}
                </td>
              </tr>
            )}
            {rows.map((p) => (
              <tr key={p.id} style={{ borderBottom: "1px solid #eee" }}>
                <td style={{ padding: "6px 0" }}>{p.mrNumber}</td>
                <td>{p.name}</td>
                <td>{p.province}</td>
                <td align="right" style={{ display: "flex", gap: 6, justifyContent: "flex-end", flexWrap: "wrap" }}>
                  <button type="button" onClick={() => setHistoryPatient(p)}>
                    History
                  </button>
                  {onBillPatient && (
                    <button type="button" onClick={() => onBillPatient(p)}>
                      Bill
                    </button>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        {historyPatient && (
          <PatientBillingHistoryPanel
            patient={historyPatient}
            onClose={() => setHistoryPatient(null)}
            onBillPatient={onBillPatient}
          />
        )}
      </section>
      <PatientRegisterForm
        onRegistered={() => setRefreshToken((n) => n + 1)}
        onBillPatient={onBillPatient}
      />
    </div>
  );
}