import { useCallback, useEffect, useState } from "react";
import { fetchTenantOutlets, type TenantOutlet } from "@/features/outlets/api";
import { isTenantAdmin } from "@/lib/api";
import type { ReportsNavigation } from "@/features/reports/reportsNavigation";
import { fetchDashboard, fetchWorkerHealth, type DashboardSummary, type WorkerHealth } from "../api";

type Props = {
  onOpenReports?: (nav: Omit<ReportsNavigation, "nonce">) => void;
  onOpenSettings?: (focus?: "fbr") => void;
};

function money(n: number) {
  return `Rs ${n.toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
}

export function DashboardPage({ onOpenReports, onOpenSettings }: Props) {
  const admin = isTenantAdmin();
  const [data, setData] = useState<DashboardSummary | null>(null);
  const [error, setError] = useState("");
  const [dateFrom, setDateFrom] = useState(() => {
    const d = new Date();
    d.setDate(d.getDate() - 30);
    return d.toISOString().slice(0, 10);
  });
  const [dateTo, setDateTo] = useState(() => new Date().toISOString().slice(0, 10));
  const [outlets, setOutlets] = useState<TenantOutlet[]>([]);
  const [outletId, setOutletId] = useState("");
  const [workerHealth, setWorkerHealth] = useState<WorkerHealth | null>(null);

  const loadDashboard = useCallback(() => {
    setError("");
    void fetchWorkerHealth()
      .then(setWorkerHealth)
      .catch(() => setWorkerHealth(null));
    void fetchDashboard({
      from: dateFrom || undefined,
      to: dateTo || undefined,
      outletId: outletId || undefined,
    })
      .then(setData)
      .catch(() => setError("Could not load dashboard"));
  }, [dateFrom, dateTo, outletId]);

  useEffect(() => {
    void fetchTenantOutlets()
      .then(setOutlets)
      .catch(() => setOutlets([]));
  }, []);

  useEffect(() => {
    loadDashboard();
  }, [loadDashboard]);

  if (error) return <p style={{ color: "crimson" }}>{error}</p>;
  if (!data) return <p>Loading…</p>;

  const fbrAlertText =
    data.fbrTokenAlert === "expired"
      ? "FBR bearer token has expired — renew in Settings"
      : data.fbrTokenAlert === "expiring_soon"
        ? `FBR token expires ${data.fbrActiveTokenExpiresAt ?? "soon"} — renew in Settings`
        : data.fbrTokenAlert === "missing_expiry"
          ? "Set FBR token expiry date in Settings"
          : null;

  const periodLabel = `${data.periodFrom} → ${data.periodTo}`;

  const reportRange = {
    from: dateFrom || undefined,
    to: dateTo || undefined,
    outletId: outletId || undefined,
  };

  const cards: {
    label: string;
    value: string;
    hint?: string;
    drillDown?: () => void;
    drillLabel?: string;
    secondaryDrillDown?: () => void;
    secondaryDrillLabel?: string;
  }[] = [
    { label: "Today's invoices", value: String(data.todayInvoiceCount) },
    { label: "Today's revenue", value: money(data.todayGrandTotal), hint: `Tax ${money(data.todayTax)}` },
    {
      label: "FBR pending (period)",
      value: String(data.fiscalPendingCount),
      hint: periodLabel,
      drillDown:
        data.fiscalPendingCount > 0 && onOpenReports
          ? () =>
              onOpenReports({
                ...reportRange,
                ledgerFailureFilter: "fbr-pending",
                scrollTo: "ledger",
              })
          : undefined,
      drillLabel: "View pending",
    },
    {
      label: "FBR failed (period)",
      value: String(data.fiscalFailedCount),
      drillDown:
        data.fiscalFailedCount > 0 && onOpenReports
          ? () =>
              onOpenReports({
                ...reportRange,
                ledgerFailureFilter: "fbr",
                scrollTo: "ledger",
              })
          : undefined,
      drillLabel: "View in ledger",
      secondaryDrillDown:
        data.fiscalFailedCount > 0 && onOpenReports
          ? () =>
              onOpenReports({
                ...reportRange,
                fiscalLogFailuresOnly: true,
                scrollTo: "fiscal-log",
              })
          : undefined,
      secondaryDrillLabel: "Open FBR log",
    },
    { label: "FBR posted (period)", value: String(data.fiscalPostedLast30Days) },
    {
      label: "PRA tax today",
      value: money(data.provincialTaxToday),
      hint: data.provincialTaxToday > 0 ? "Punjab service tax collected" : undefined,
    },
    {
      label: "PRA tax (period)",
      value: money(data.provincialTaxLast30Days),
      hint: `${data.provincialTaxableInvoicesLast30Days} taxable invoice(s)`,
    },
    { label: "PRA posted (period)", value: String(data.provincialPostedLast30Days) },
    { label: "PRA submissions today", value: String(data.provincialSubmissionsToday) },
    {
      label: "PRA failed (period)",
      value: String(data.provincialFailedLast30Days),
      drillDown:
        data.provincialFailedLast30Days > 0 && onOpenReports
          ? () =>
              onOpenReports({
                ...reportRange,
                ledgerFailureFilter: "pra",
                praLogFailuresOnly: true,
                scrollTo: "ledger",
              })
          : undefined,
      drillLabel: "View in ledger",
      secondaryDrillDown:
        data.provincialFailedLast30Days > 0 && onOpenReports
          ? () =>
              onOpenReports({
                ...reportRange,
                praLogFailuresOnly: true,
                scrollTo: "pra-log",
              })
          : undefined,
      secondaryDrillLabel: "Open PRA log",
    },
    {
      label: "Outbox pending",
      value: String(data.outboxPendingCount),
      hint: data.outboxPendingCount > 0 ? "Run Workers" : undefined,
      drillDown:
        data.outboxPendingCount > 0 && onOpenReports
          ? () =>
              onOpenReports({
                ...reportRange,
                ledgerFailureFilter: "action-needed",
                scrollTo: "ledger",
              })
          : undefined,
      drillLabel: "View in ledger",
    },
  ];

  const maxMonthly = Math.max(1, ...data.monthlyRevenue.map((m) => m.grandTotal));
  const workerStale =
    workerHealth != null &&
    (!workerHealth.reachable || workerHealth.status !== "healthy");
  const showWorkerAlert =
    workerStale && (data.outboxPendingCount > 0 || data.fiscalPendingCount > 0);

  return (
    <div style={{ display: "grid", gap: 16 }}>
      <header>
        <h2 style={{ margin: 0 }}>Operations dashboard</h2>
        <p style={{ margin: "4px 0 0", color: "#666", fontSize: 14 }}>As of {data.asOfDate} (UTC)</p>
      </header>
      <div
        style={{
          display: "flex",
          flexWrap: "wrap",
          gap: 12,
          alignItems: "flex-end",
          padding: 12,
          borderRadius: 8,
          border: "1px solid #e0e0e0",
          background: "#fafafa",
        }}
      >
        <label style={{ display: "grid", gap: 4, fontSize: 13 }}>
          From
          <input type="date" value={dateFrom} onChange={(e) => setDateFrom(e.target.value)} />
        </label>
        <label style={{ display: "grid", gap: 4, fontSize: 13 }}>
          To
          <input type="date" value={dateTo} onChange={(e) => setDateTo(e.target.value)} />
        </label>
        <label style={{ display: "grid", gap: 4, fontSize: 13 }}>
          Outlet
          <select value={outletId} onChange={(e) => setOutletId(e.target.value)} style={{ minWidth: 160 }}>
            <option value="">All outlets</option>
            {outlets.map((o) => (
              <option key={o.id} value={o.id}>
                {o.name}
              </option>
            ))}
          </select>
        </label>
        <button type="button" onClick={loadDashboard}>
          Apply
        </button>
      </div>
      {showWorkerAlert && (
        <p
          role="alert"
          style={{
            margin: 0,
            padding: 12,
            borderRadius: 8,
            background: "#fde8e8",
            border: "1px solid #e8a0a0",
            fontSize: 14,
          }}
        >
          {data.outboxPendingCount} outbox message(s) waiting
          {data.fiscalPendingCount > 0 ? ` · ${data.fiscalPendingCount} invoice(s) FBR pending in period` : ""} — workers
          look {workerHealth?.reachable ? workerHealth.status : "offline"}. Run <code>MedTax.Workers</code> on port
          5081, or open <strong>Outbox pending → View in ledger</strong> to retry from Reports. See the <strong>Help</strong>{" "}
          tab for runbooks.
        </p>
      )}
      {workerHealth && data.outboxPendingCount === 0 && workerHealth.reachable && workerHealth.status === "healthy" && (
        <p style={{ margin: 0, fontSize: 13, color: "#2a7" }}>
          Outbox workers healthy
          {workerHealth.lastDispatchUtc ? ` · last dispatch ${workerHealth.lastDispatchUtc}` : ""}
        </p>
      )}
      {fbrAlertText && (
        <p
          role="alert"
          style={{
            margin: 0,
            padding: 12,
            borderRadius: 8,
            background: data.fbrTokenAlert === "expired" ? "#fde8e8" : "#fff8e6",
            border: `1px solid ${data.fbrTokenAlert === "expired" ? "#e8a0a0" : "#e8d090"}`,
            fontSize: 14,
          }}
        >
          {fbrAlertText}
          {admin && onOpenSettings ? (
            <>
              {" "}
              <button type="button" style={{ fontSize: 14 }} onClick={() => onOpenSettings("fbr")}>
                Open FBR settings
              </button>
            </>
          ) : (
            <span style={{ display: "block", marginTop: 6, fontSize: 13 }}>
              Ask your tenant administrator to renew FBR tokens under Settings.
            </span>
          )}
        </p>
      )}
      <div
        style={{
          display: "grid",
          gridTemplateColumns: "repeat(auto-fill, minmax(160px, 1fr))",
          gap: 12,
        }}
      >
        {cards.map((c) => (
          <article
            key={c.label}
            style={{
              padding: 16,
              borderRadius: 8,
              border: "1px solid #e0e0e0",
              background: "#fafafa",
            }}
          >
            <div style={{ fontSize: 12, color: "#666" }}>{c.label}</div>
            <div style={{ fontSize: 22, fontWeight: 600, marginTop: 4 }}>{c.value}</div>
            {c.hint && <div style={{ fontSize: 12, color: "#888", marginTop: 4 }}>{c.hint}</div>}
            {(c.drillDown || c.secondaryDrillDown) && (
              <div style={{ display: "flex", flexWrap: "wrap", gap: 6, marginTop: 10 }}>
                {c.drillDown && (
                  <button type="button" onClick={c.drillDown} style={{ fontSize: 12 }}>
                    {c.drillLabel ?? "View in Reports"}
                  </button>
                )}
                {c.secondaryDrillDown && (
                  <button type="button" onClick={c.secondaryDrillDown} style={{ fontSize: 12 }}>
                    {c.secondaryDrillLabel ?? "More"}
                  </button>
                )}
              </div>
            )}
          </article>
        ))}
      </div>

      <section
        style={{
          padding: 16,
          borderRadius: 8,
          border: "1px solid #e2e8f0",
          background: "#f4f8fc",
        }}
      >
        <h3 style={{ margin: "0 0 8px", fontSize: 16 }}>FBR compliance</h3>
        <p style={{ margin: "0 0 12px", fontSize: 13, color: "#666" }}>
          Invoices at or above the FBR fee threshold queue <code>FiscalPost</code> after billing. Submission log dates use
          UTC; ledger uses invoice date.
        </p>
        <dl
          style={{
            margin: 0,
            display: "grid",
            gridTemplateColumns: "repeat(auto-fill, minmax(200px, 1fr))",
            gap: 12,
            fontSize: 14,
          }}
        >
          <div>
            <dt style={{ margin: 0, color: "#666", fontSize: 12 }}>Failed in period (invoices)</dt>
            <dd style={{ margin: "4px 0 0", fontWeight: 600, color: data.fiscalFailedCount > 0 ? "#c60" : undefined }}>
              {data.fiscalFailedCount}
              {data.fiscalFailedCount > 0 && onOpenReports && (
                <>
                  {" "}
                  <button
                    type="button"
                    style={{ fontSize: 12 }}
                    onClick={() =>
                      onOpenReports({
                        ...reportRange,
                        fiscalLogFailuresOnly: true,
                        scrollTo: "fiscal-log",
                      })
                    }
                  >
                    Open FBR log
                  </button>
                </>
              )}
            </dd>
          </div>
          <div>
            <dt style={{ margin: 0, color: "#666", fontSize: 12 }}>Pending in period</dt>
            <dd style={{ margin: "4px 0 0", fontWeight: 600 }}>{data.fiscalPendingCount}</dd>
          </div>
          <div>
            <dt style={{ margin: 0, color: "#666", fontSize: 12 }}>Posted (submission log)</dt>
            <dd style={{ margin: "4px 0 0", fontWeight: 600 }}>{data.fiscalPostedLast30Days}</dd>
          </div>
        </dl>
      </section>

      <section
        style={{
          padding: 16,
          borderRadius: 8,
          border: "1px solid #e8e0f0",
          background: "#f9f7fc",
        }}
      >
        <h3 style={{ margin: "0 0 8px", fontSize: 16 }}>PRA compliance (Punjab)</h3>
        <p style={{ margin: "0 0 12px", fontSize: 13, color: "#666" }}>
          Provincial service tax is computed on Punjab consultations at or above Rs 1,500 (16%). Workers post to PRA via
          the provincial outbox after billing.
        </p>
        <dl
          style={{
            margin: 0,
            display: "grid",
            gridTemplateColumns: "repeat(auto-fill, minmax(200px, 1fr))",
            gap: 12,
            fontSize: 14,
          }}
        >
          <div>
            <dt style={{ margin: 0, color: "#666", fontSize: 12 }}>Tax collected (period)</dt>
            <dd style={{ margin: "4px 0 0", fontWeight: 600 }}>{money(data.provincialTaxLast30Days)}</dd>
          </div>
          <div>
            <dt style={{ margin: 0, color: "#666", fontSize: 12 }}>Successful PRA posts (period)</dt>
            <dd style={{ margin: "4px 0 0", fontWeight: 600 }}>{data.provincialPostedLast30Days}</dd>
          </div>
          <div>
            <dt style={{ margin: 0, color: "#666", fontSize: 12 }}>Open failures (period)</dt>
            <dd style={{ margin: "4px 0 0", fontWeight: 600, color: data.provincialFailedLast30Days > 0 ? "#c60" : undefined }}>
              {data.provincialFailedLast30Days}
              {data.provincialFailedLast30Days > 0 && onOpenReports && (
                <>
                  {" "}
                  <button
                    type="button"
                    style={{ fontSize: 12 }}
                    onClick={() =>
                      onOpenReports({
                        ...reportRange,
                        praLogFailuresOnly: true,
                        scrollTo: "pra-log",
                      })
                    }
                  >
                    Open PRA log
                  </button>
                </>
              )}
            </dd>
          </div>
        </dl>
      </section>

      <section
        style={{
          padding: 16,
          borderRadius: 8,
          border: "1px solid #e0e0e0",
          background: "#fafafa",
        }}
      >
        <h3 style={{ margin: "0 0 12px", fontSize: 16 }}>
          Revenue by outlet ({data.periodFrom} → {data.periodTo})
        </h3>
        <table style={{ width: "100%", borderCollapse: "collapse", fontSize: 14 }}>
          <thead>
            <tr>
              <th align="left">Outlet</th>
              <th align="right">Invoices</th>
              <th align="right">Total</th>
            </tr>
          </thead>
          <tbody>
            {data.outletRevenueLast30Days.length === 0 && (
              <tr>
                <td colSpan={3} style={{ padding: "8px 0", color: "#666" }}>
                  No invoices in this period.
                </td>
              </tr>
            )}
            {data.outletRevenueLast30Days.map((row) => (
              <tr key={row.outletName}>
                <td style={{ padding: "6px 0" }}>{row.outletName}</td>
                <td align="right">{row.invoiceCount}</td>
                <td align="right">{money(row.grandTotal)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>

      <section
        style={{
          padding: 16,
          borderRadius: 8,
          border: "1px solid #e0e0e0",
          background: "#fafafa",
        }}
      >
        <h3 style={{ margin: "0 0 12px", fontSize: 16 }}>Revenue (last 6 months, UTC)</h3>
        <div
          style={{
            display: "grid",
            gridTemplateColumns: `repeat(${data.monthlyRevenue.length}, minmax(0, 1fr))`,
            gap: 8,
            alignItems: "end",
            minHeight: 140,
          }}
        >
          {data.monthlyRevenue.map((m) => {
            const barPx =
              m.grandTotal <= 0 ? 2 : Math.max(10, Math.round((m.grandTotal / maxMonthly) * 100));
            return (
              <div
                key={m.month}
                style={{ display: "flex", flexDirection: "column", gap: 6, alignItems: "center", justifyContent: "flex-end" }}
              >
                <div
                  title={`${m.invoiceCount} invoice(s)`}
                  style={{
                    width: "100%",
                    maxWidth: 48,
                    height: barPx,
                    background: "#3b6ea8",
                    borderRadius: 4,
                  }}
                />
                <span style={{ fontSize: 11, color: "#666" }}>{m.month.slice(5)}</span>
                <span style={{ fontSize: 11, fontWeight: 600 }}>{money(m.grandTotal)}</span>
              </div>
            );
          })}
        </div>
      </section>
    </div>
  );
}