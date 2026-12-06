import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { downloadBillingLedgerRowsCsv } from "../ledgerClientCsv";
import { downloadFiscalLogRowsCsv } from "../fiscalClientCsv";
import { downloadProvincialLogRowsCsv } from "../provincialClientCsv";
import type { ReportsNavigation } from "../reportsNavigation";
import {
  downloadBillingLedgerCsv,
  downloadFiscalLogCsv,
  downloadProvincialLogCsv,
  downloadServiceRevenueCsv,
  fetchBillingLedger,
  fetchFiscalLog,
  fetchProvincialLog,
  fetchServiceRevenue,
  type ServiceRevenueRow,
  retryCreditFbrPosting,
  retryFbrPosting,
  retryCreditPraPosting,
  retryPraPosting,
  type BillingLedgerRow,
  type ProvincialLogRow,
  type ReportRange,
} from "../api";
import { InvoiceDetailModal } from "@/features/billing/components/InvoiceDetailModal";
import { getPatient } from "@/features/patients/api";
import type { Patient } from "@/features/patients/api";
import { fetchTenantOutlets, type TenantOutlet } from "@/features/outlets/api";

const FBR_LABEL: Record<number, string> = {
  0: "Not required",
  1: "Pending",
  2: "Posted",
  3: "Failed",
};

function praLedgerLabel(row: BillingLedgerRow): string {
  if (row.taxAmount <= 0) return "—";
  if (row.invoicePraFailed == null) return "Pending";
  return row.invoicePraFailed ? "Failed" : "Posted";
}

function praCreditLedgerLabel(row: BillingLedgerRow): string {
  if (!row.creditNotePraApplicable) return "—";
  if (row.creditNotePraFailed == null) return "Pending";
  return row.creditNotePraFailed ? "Failed" : "Posted";
}

function ledgerRowHasFbrFailure(row: BillingLedgerRow): boolean {
  return row.fiscalStatus === 3 || row.latestCreditNoteFiscalStatus === 3;
}

function ledgerRowHasFbrPending(row: BillingLedgerRow): boolean {
  return row.fiscalStatus === 1 || row.latestCreditNoteFiscalStatus === 1;
}

function ledgerRowHasPraFailure(row: BillingLedgerRow): boolean {
  return row.invoicePraFailed === true || row.creditNotePraFailed === true;
}

function ledgerRowNeedsWorkerAction(row: BillingLedgerRow): boolean {
  return ledgerRowHasFbrPending(row) || ledgerRowHasFbrFailure(row) || ledgerRowHasPraFailure(row);
}

type ReportsPageProps = {
  navigation?: ReportsNavigation | null;
  onNavigationConsumed?: () => void;
  onBillPatient?: (patient: Patient) => void;
};

export function ReportsPage({ navigation = null, onNavigationConsumed, onBillPatient }: ReportsPageProps = {}) {
  const [ledger, setLedger] = useState<BillingLedgerRow[]>([]);
  const [fiscal, setFiscal] = useState<Array<{ invoiceNumber: string; success: boolean; irn?: string; errorMessage?: string }>>([]);
  const [provincial, setProvincial] = useState<ProvincialLogRow[]>([]);
  const [serviceRevenue, setServiceRevenue] = useState<ServiceRevenueRow[]>([]);
  const [retryingFbrId, setRetryingFbrId] = useState<string | null>(null);
  const [retryingPraId, setRetryingPraId] = useState<string | null>(null);
  const [retryError, setRetryError] = useState("");
  const [exporting, setExporting] = useState<"ledger" | "fiscal" | "pra" | "services" | null>(null);
  const [viewBillingId, setViewBillingId] = useState<string | null>(null);
  const [billingPatientId, setBillingPatientId] = useState<string | null>(null);
  const [dateFrom, setDateFrom] = useState(() => {
    const d = new Date();
    d.setDate(d.getDate() - 30);
    return d.toISOString().slice(0, 10);
  });
  const [dateTo, setDateTo] = useState(() => new Date().toISOString().slice(0, 10));
  const [outlets, setOutlets] = useState<TenantOutlet[]>([]);
  const [invoiceOutletId, setInvoiceOutletId] = useState("");
  const [ledgerFailureFilter, setLedgerFailureFilter] = useState<
    "fbr" | "fbr-pending" | "pra" | "action-needed" | null
  >(null);
  const [ledgerSearch, setLedgerSearch] = useState("");
  const [debouncedLedgerSearch, setDebouncedLedgerSearch] = useState("");
  const [ledgerPatientId, setLedgerPatientId] = useState("");
  const [praLogFailuresOnly, setPraLogFailuresOnly] = useState(false);
  const [fiscalLogFailuresOnly, setFiscalLogFailuresOnly] = useState(false);
  const ledgerSectionRef = useRef<HTMLElement>(null);
  const fiscalLogSectionRef = useRef<HTMLElement>(null);
  const praLogSectionRef = useRef<HTMLElement>(null);

  const dateRange = useCallback(
    () => ({
      from: dateFrom || undefined,
      to: dateTo || undefined,
    }),
    [dateFrom, dateTo],
  );

  useEffect(() => {
    const handle = window.setTimeout(() => setDebouncedLedgerSearch(ledgerSearch), 300);
    return () => window.clearTimeout(handle);
  }, [ledgerSearch]);

  const invoiceReportRange = useCallback((): ReportRange => {
    const q = debouncedLedgerSearch.trim();
    return {
      ...dateRange(),
      outletId: invoiceOutletId || undefined,
      patientId: ledgerPatientId || undefined,
      search: q.length >= 2 ? q : undefined,
    };
  }, [dateRange, invoiceOutletId, ledgerPatientId, debouncedLedgerSearch]);

  useEffect(() => {
    void fetchTenantOutlets()
      .then(setOutlets)
      .catch(() => setOutlets([]));
  }, []);

  const reloadReports = useCallback(() => {
    const { from, to } = dateRange();
    const invoiceRange = invoiceReportRange();
    void fetchBillingLedger(invoiceRange).then(setLedger);
    void fetchServiceRevenue(invoiceRange).then(setServiceRevenue);
    void fetchFiscalLog(from, to).then(setFiscal);
    void fetchProvincialLog(from, to).then(setProvincial);
  }, [dateRange, invoiceReportRange]);

  useEffect(() => {
    reloadReports();
  }, [reloadReports]);

  useEffect(() => {
    if (!navigation) return;
    if (navigation.from !== undefined) setDateFrom(navigation.from);
    if (navigation.to !== undefined) setDateTo(navigation.to);
    setInvoiceOutletId(navigation.outletId ?? "");
    setLedgerPatientId(navigation.patientId ?? "");
    if (navigation.ledgerSearch !== undefined) setLedgerSearch(navigation.ledgerSearch);
    setLedgerFailureFilter(navigation.ledgerFailureFilter ?? null);
    setPraLogFailuresOnly(navigation.praLogFailuresOnly ?? false);
    setFiscalLogFailuresOnly(navigation.fiscalLogFailuresOnly ?? false);
    onNavigationConsumed?.();
    window.setTimeout(() => {
      const target =
        navigation.scrollTo === "pra-log"
          ? praLogSectionRef
          : navigation.scrollTo === "fiscal-log"
            ? fiscalLogSectionRef
            : ledgerSectionRef;
      target.current?.scrollIntoView({ behavior: "smooth", block: "start" });
    }, 300);
  }, [navigation?.nonce, navigation, onNavigationConsumed]);

  const visibleLedger = useMemo(() => {
    let rows = ledger;
    if (ledgerFailureFilter === "fbr") rows = rows.filter(ledgerRowHasFbrFailure);
    else if (ledgerFailureFilter === "fbr-pending") rows = rows.filter(ledgerRowHasFbrPending);
    else if (ledgerFailureFilter === "pra") rows = rows.filter(ledgerRowHasPraFailure);
    else if (ledgerFailureFilter === "action-needed") rows = rows.filter(ledgerRowNeedsWorkerAction);
    return rows;
  }, [ledger, ledgerFailureFilter]);

  const visibleProvincial = useMemo(
    () => (praLogFailuresOnly ? provincial.filter((r) => !r.success) : provincial),
    [provincial, praLogFailuresOnly],
  );

  const visibleFiscal = useMemo(
    () => (fiscalLogFailuresOnly ? fiscal.filter((r) => !r.success) : fiscal),
    [fiscal, fiscalLogFailuresOnly],
  );

  function onBillFromLedger(row: BillingLedgerRow) {
    if (!onBillPatient) return;
    setBillingPatientId(row.patientId);
    void getPatient(row.patientId)
      .then((patient) => onBillPatient(patient))
      .catch(() => setRetryError(`Could not load patient ${row.mrNumber}`))
      .finally(() => setBillingPatientId(null));
  }

  async function onRetryLedgerCreditPra(row: BillingLedgerRow) {
    setRetryError("");
    setRetryingPraId(row.id);
    try {
      await retryCreditPraPosting(row.id);
      reloadReports();
    } catch {
      setRetryError(`Could not queue credit PRA retry for ${row.invoiceNumber}`);
    } finally {
      setRetryingPraId(null);
    }
  }

  async function onRetryLedgerPra(row: BillingLedgerRow) {
    setRetryError("");
    setRetryingPraId(row.id);
    try {
      await retryPraPosting(row.id);
      reloadReports();
    } catch {
      setRetryError(`Could not queue PRA retry for ${row.invoiceNumber}`);
    } finally {
      setRetryingPraId(null);
    }
  }

  async function onRetryLedgerCreditFbr(row: BillingLedgerRow) {
    setRetryError("");
    setRetryingFbrId(row.id);
    try {
      await retryCreditFbrPosting(row.id);
      reloadReports();
    } catch {
      setRetryError(`Could not queue credit FBR retry for ${row.invoiceNumber}`);
    } finally {
      setRetryingFbrId(null);
    }
  }

  async function onRetryFbr(row: BillingLedgerRow) {
    setRetryError("");
    setRetryingFbrId(row.id);
    try {
      await retryFbrPosting(row.id);
      reloadReports();
    } catch {
      setRetryError(`Could not queue FBR retry for ${row.invoiceNumber}`);
    } finally {
      setRetryingFbrId(null);
    }
  }

  const serverLedgerFiltered =
    debouncedLedgerSearch.trim().length >= 2 || ledgerPatientId.trim().length > 0;
  const ledgerExportIsFiltered = ledgerFailureFilter !== null || serverLedgerFiltered;

  async function onExport(kind: "ledger" | "fiscal" | "pra" | "services") {
    setRetryError("");
    setExporting(kind);
    const { from, to } = dateRange();
    const invoiceRange = invoiceReportRange();
    try {
      if (kind === "ledger") {
        if (ledgerFailureFilter !== null) {
          downloadBillingLedgerRowsCsv(
            visibleLedger,
            `billing-ledger-filtered-${new Date().toISOString().slice(0, 10)}.csv`,
          );
        } else {
          await downloadBillingLedgerCsv(invoiceRange);
        }
      }
      else if (kind === "fiscal" && fiscalLogFailuresOnly) {
        downloadFiscalLogRowsCsv(
          visibleFiscal,
          `fbr-submission-log-failures-${new Date().toISOString().slice(0, 10)}.csv`,
        );
      } else if (kind === "fiscal") await downloadFiscalLogCsv(from, to);
      else if (kind === "services") await downloadServiceRevenueCsv(invoiceRange);
      else if (kind === "pra" && praLogFailuresOnly) {
        downloadProvincialLogRowsCsv(
          visibleProvincial,
          `pra-submission-log-failures-${new Date().toISOString().slice(0, 10)}.csv`,
        );
      } else await downloadProvincialLogCsv(from, to);
    } catch {
      setRetryError(`Could not export ${kind} CSV`);
    } finally {
      setExporting(null);
    }
  }

  async function onRetryPra(row: ProvincialLogRow) {
    setRetryError("");
    setRetryingPraId(row.billingId);
    try {
      if (row.rail === "PRA-CREDIT") await retryCreditPraPosting(row.retryBillingId);
      else await retryPraPosting(row.retryBillingId);
      reloadReports();
    } catch {
      setRetryError(`Could not queue PRA retry for ${row.invoiceNumber}`);
    } finally {
      setRetryingPraId(null);
    }
  }

  return (
    <div style={{ display: "grid", gap: 24 }}>
      <section
        style={{
          display: "flex",
          flexWrap: "wrap",
          gap: 12,
          alignItems: "end",
          padding: 12,
          border: "1px solid #e0e0e0",
          borderRadius: 8,
        }}
      >
        <label style={{ display: "grid", gap: 4, fontSize: 14 }}>
          From
          <input type="date" value={dateFrom} onChange={(e) => setDateFrom(e.target.value)} />
        </label>
        <label style={{ display: "grid", gap: 4, fontSize: 14 }}>
          To
          <input type="date" value={dateTo} onChange={(e) => setDateTo(e.target.value)} />
        </label>
        <label style={{ display: "grid", gap: 4, fontSize: 14 }}>
          Outlet (ledger &amp; services)
          <select
            value={invoiceOutletId}
            onChange={(e) => setInvoiceOutletId(e.target.value)}
            style={{ minWidth: 160 }}
          >
            <option value="">All outlets</option>
            {outlets.map((o) => (
              <option key={o.id} value={o.id}>
                {o.name}
              </option>
            ))}
          </select>
        </label>
        <button type="button" onClick={() => reloadReports()}>
          Apply
        </button>
        <button
          type="button"
          onClick={() => {
            setDateFrom("");
            setDateTo("");
            setInvoiceOutletId("");
            setLedgerSearch("");
            setLedgerPatientId("");
          }}
        >
          Reset filters
        </button>
        <span style={{ fontSize: 12, color: "#666", flex: "1 1 220px" }}>
          Ledger and service revenue share invoice date and outlet. FBR/PRA logs use submission date (UTC) and are not
          filtered by outlet.
        </span>
      </section>
      <section>
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 12 }}>
          <h2 style={{ margin: 0 }}>Service-wise revenue</h2>
          <button type="button" disabled={exporting !== null} onClick={() => void onExport("services")}>
            {exporting === "services" ? "Exporting…" : "Export CSV"}
          </button>
        </div>
        <table style={{ width: "100%", borderCollapse: "collapse", fontSize: 14, marginTop: 12 }}>
          <thead>
            <tr>
              <th align="left">Service</th>
              <th align="right">Qty</th>
              <th align="right">Invoices</th>
              <th align="right">Subtotal</th>
              <th align="right">Tax</th>
              <th align="right">Total</th>
            </tr>
          </thead>
          <tbody>
            {serviceRevenue.map((row) => (
              <tr key={row.serviceName}>
                <td>{row.serviceName}</td>
                <td align="right">{row.quantity}</td>
                <td align="right">{row.invoiceCount}</td>
                <td align="right">{row.subtotal.toFixed(2)}</td>
                <td align="right">{row.taxAmount.toFixed(2)}</td>
                <td align="right">{row.grandTotal.toFixed(2)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>
      <section ref={ledgerSectionRef}>
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 12 }}>
          <h2 style={{ margin: 0 }}>Billing ledger</h2>
          <button type="button" disabled={exporting !== null} onClick={() => void onExport("ledger")}>
            {exporting === "ledger"
              ? "Exporting…"
              : ledgerExportIsFiltered
                ? "Export filtered CSV"
                : "Export CSV"}
          </button>
        </div>
        <div
          style={{
            marginTop: 12,
            display: "flex",
            flexWrap: "wrap",
            gap: 12,
            alignItems: "end",
          }}
        >
          <label style={{ display: "grid", gap: 4, fontSize: 13, flex: "1 1 200px" }}>
            Search ledger
            <input
              type="search"
              placeholder="Invoice, patient, or MR# (min 2 chars)"
              value={ledgerSearch}
              onChange={(e) => setLedgerSearch(e.target.value)}
            />
          </label>
          {ledgerPatientId && (
            <p style={{ margin: 0, fontSize: 13, color: "#444" }}>
              Patient filter active ({visibleLedger.length} row{visibleLedger.length === 1 ? "" : "s"}).{" "}
              <button type="button" onClick={() => setLedgerPatientId("")}>
                Clear patient filter
              </button>
            </p>
          )}
          {ledgerFailureFilter && (
            <p style={{ margin: 0, fontSize: 13, color: "#444" }}>
              Filter:{" "}
              {ledgerFailureFilter === "fbr"
                ? "FBR failures"
                : ledgerFailureFilter === "fbr-pending"
                  ? "FBR pending"
                  : ledgerFailureFilter === "action-needed"
                    ? "Needs worker action"
                    : "PRA failures"}{" "}
              ({visibleLedger.length} row{visibleLedger.length === 1 ? "" : "s"}).{" "}
              <button type="button" onClick={() => setLedgerFailureFilter(null)}>
                Clear filter
              </button>
            </p>
          )}
        </div>
        <div style={{ overflowX: "auto", marginTop: 12 }}>
        <table style={{ width: "100%", minWidth: 1040, borderCollapse: "collapse", fontSize: 14 }}>
          <thead>
            <tr>
              <th align="left">Date</th>
              <th align="left">Invoice</th>
              <th align="left">Outlet</th>
              <th align="left">Patient</th>
              <th align="left">MR#</th>
              <th align="right">Total</th>
              <th align="left">FBR</th>
              <th align="left">PRA</th>
              <th align="left">Credits</th>
              <th align="left">IRN</th>
              <th align="left">Actions</th>
            </tr>
          </thead>
          <tbody>
            {visibleLedger.length === 0 && (ledgerFailureFilter || ledgerSearch.trim().length >= 2) && (
              <tr>
                <td colSpan={11} style={{ padding: "12px 0", color: "#666" }}>
                  No invoices match the current filters.
                </td>
              </tr>
            )}
            {visibleLedger.map((r) => (
              <tr key={r.id}>
                <td>{r.invoiceDate}</td>
                <td>{r.invoiceNumber}</td>
                <td>{r.outletName}</td>
                <td>{r.patientName}</td>
                <td>
                  {onBillPatient ? (
                    <button
                      type="button"
                      title="Bill this patient"
                      onClick={() => onBillFromLedger(r)}
                      disabled={billingPatientId === r.patientId}
                      style={{ padding: 0, border: "none", background: "none", color: "#2563eb", cursor: "pointer", textDecoration: "underline", font: "inherit" }}
                    >
                      {billingPatientId === r.patientId ? "…" : r.mrNumber}
                    </button>
                  ) : (
                    r.mrNumber
                  )}
                </td>
                <td align="right">{r.grandTotal.toFixed(2)}</td>
                <td>
                  <span>Inv: {FBR_LABEL[r.fiscalStatus] ?? r.fiscalStatus}</span>
                  {r.creditNoteCount > 0 && r.latestCreditNoteFiscalStatus != null && (
                    <span style={{ display: "block", fontSize: 12, color: "#555" }}>
                      Cr: {FBR_LABEL[r.latestCreditNoteFiscalStatus] ?? r.latestCreditNoteFiscalStatus}
                    </span>
                  )}
                </td>
                <td>
                  <span>Inv: {praLedgerLabel(r)}</span>
                  {r.creditNoteCount > 0 && (
                    <span style={{ display: "block", fontSize: 12, color: "#555" }}>
                      Cr: {praCreditLedgerLabel(r)}
                    </span>
                  )}
                </td>
                <td>
                  {r.creditNoteCount === 0
                    ? "—"
                    : `${r.creditNoteCount} · Rs ${r.totalCreditedGrandTotal.toFixed(2)}${r.canIssueMoreCredit ? " · partial" : ""}`}
                </td>
                <td>{r.fbrIrn ?? "—"}</td>
                <td style={{ display: "flex", gap: 6, flexWrap: "wrap" }}>
                  <button type="button" onClick={() => setViewBillingId(r.id)}>
                    View
                  </button>
                  {onBillPatient && (
                    <button type="button" disabled={billingPatientId === r.patientId} onClick={() => onBillFromLedger(r)}>
                      {billingPatientId === r.patientId ? "Opening…" : "Bill"}
                    </button>
                  )}
                  {r.fiscalStatus === 3 && (
                    <button type="button" disabled={retryingFbrId === r.id} onClick={() => void onRetryFbr(r)}>
                      {retryingFbrId === r.id ? "Queueing…" : "Retry FBR"}
                    </button>
                  )}
                  {r.latestCreditNoteFiscalStatus === 3 && (
                    <button type="button" disabled={retryingFbrId === r.id} onClick={() => void onRetryLedgerCreditFbr(r)}>
                      {retryingFbrId === r.id ? "Queueing…" : "Retry credit FBR"}
                    </button>
                  )}
                  {r.invoicePraFailed === true && (
                    <button type="button" disabled={retryingPraId === r.id} onClick={() => void onRetryLedgerPra(r)}>
                      {retryingPraId === r.id ? "Queueing…" : "Retry PRA"}
                    </button>
                  )}
                  {r.creditNotePraFailed === true && (
                    <button
                      type="button"
                      disabled={retryingPraId === r.id}
                      onClick={() => void onRetryLedgerCreditPra(r)}
                    >
                      {retryingPraId === r.id ? "Queueing…" : "Retry credit PRA"}
                    </button>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        </div>
        {retryError && <p style={{ color: "crimson", fontSize: 14 }}>{retryError}</p>}
        <p style={{ margin: "8px 0 0", fontSize: 12, color: "#666" }}>
          Retry actions re-queue <code>FiscalPost</code>, <code>FiscalCreditPost</code>, <code>ProvincialPost</code>, or{" "}
          <code>ProvincialCreditPost</code>; run MedTax.Workers to process them. See{" "}
          <code>docs/operations/FBR_PRA_RETRIES.md</code>.
        </p>
      </section>
      <section ref={fiscalLogSectionRef}>
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 12, flexWrap: "wrap" }}>
          <h2 style={{ margin: 0 }}>FBR submission log</h2>
          <label style={{ display: "flex", gap: 6, alignItems: "center", fontSize: 13 }}>
            <input
              type="checkbox"
              checked={fiscalLogFailuresOnly}
              onChange={(e) => setFiscalLogFailuresOnly(e.target.checked)}
            />
            Failures only
          </label>
          <button type="button" disabled={exporting !== null} onClick={() => void onExport("fiscal")}>
            {exporting === "fiscal"
              ? "Exporting…"
              : fiscalLogFailuresOnly
                ? "Export failures CSV"
                : "Export CSV"}
          </button>
        </div>
        <table style={{ width: "100%", borderCollapse: "collapse", fontSize: 14, marginTop: 12 }}>
          <thead>
            <tr>
              <th align="left">Invoice</th>
              <th align="left">Status</th>
              <th align="left">IRN / error</th>
            </tr>
          </thead>
          <tbody>
            {visibleFiscal.length === 0 && fiscalLogFailuresOnly && (
              <tr>
                <td colSpan={3} style={{ padding: "8px 0", color: "#666" }}>
                  No failed submissions in this date range.
                </td>
              </tr>
            )}
            {visibleFiscal.map((r, i) => (
              <tr key={`${r.invoiceNumber}-${i}`}>
                <td>{r.invoiceNumber}</td>
                <td>{r.success ? "Posted" : "Failed"}</td>
                <td>{r.irn ?? r.errorMessage ?? "—"}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>
      <section ref={praLogSectionRef}>
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 12, flexWrap: "wrap" }}>
          <h2 style={{ margin: 0 }}>PRA (Punjab) submission log</h2>
          <label style={{ display: "flex", gap: 6, alignItems: "center", fontSize: 13 }}>
            <input
              type="checkbox"
              checked={praLogFailuresOnly}
              onChange={(e) => setPraLogFailuresOnly(e.target.checked)}
            />
            Failures only
          </label>
          <button type="button" disabled={exporting !== null} onClick={() => void onExport("pra")}>
            {exporting === "pra"
              ? "Exporting…"
              : praLogFailuresOnly
                ? "Export failures CSV"
                : "Export CSV"}
          </button>
        </div>
        <table style={{ width: "100%", borderCollapse: "collapse", fontSize: 14, marginTop: 12 }}>
          <thead>
            <tr>
              <th align="left">Invoice</th>
              <th align="left">Rail</th>
              <th align="left">Status</th>
              <th align="left">Reference / error</th>
              <th align="left">Actions</th>
            </tr>
          </thead>
          <tbody>
            {visibleProvincial.map((r, i) => (
              <tr key={`${r.invoiceNumber}-${i}`}>
                <td>{r.invoiceNumber}</td>
                <td>{r.rail}</td>
                <td>{r.success ? "Posted" : "Failed"}</td>
                <td>{r.referenceNo ?? r.errorMessage ?? "—"}</td>
                <td>
                  {!r.success ? (
                    <button
                      type="button"
                      disabled={retryingPraId === r.billingId}
                      onClick={() => void onRetryPra(r)}
                    >
                      {retryingPraId === r.billingId ? "Queueing…" : "Retry PRA"}
                    </button>
                  ) : (
                    "—"
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        <p style={{ margin: "8px 0 0", fontSize: 12, color: "#666" }}>
          Retry re-queues <code>ProvincialPost</code> or <code>ProvincialCreditPost</code> when the latest attempt failed; run
          Workers to process it.
        </p>
      </section>

      {viewBillingId && (
        <InvoiceDetailModal billingId={viewBillingId} onClose={() => setViewBillingId(null)} />
      )}
    </div>
  );
}