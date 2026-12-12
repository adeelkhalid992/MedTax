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
import { DateRangeFilterBar } from "@/components/DateRangeFilterBar";
import { PageHeader } from "@/components/PageHeader";
import { cn } from "@/lib/utils";
import { TableSkeleton } from "@/components/skeletons/TableSkeleton";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { fbrStatusVariant } from "@/lib/fiscalStatus";
import { toast } from "sonner";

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

type ReportsTab = "ledger" | "compliance" | "services";
type ComplianceLogFilter = "all" | "fbr" | "pra";

type ReportsPageProps = {
  navigation?: ReportsNavigation | null;
  onNavigationConsumed?: () => void;
  onBillPatient?: (patient: Patient) => void;
};

const REPORT_TABS: { id: ReportsTab; label: string }[] = [
  { id: "ledger", label: "Billing ledger" },
  { id: "compliance", label: "Compliance logs" },
  { id: "services", label: "Services" },
];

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
  const [loading, setLoading] = useState(true);
  const [reportsTab, setReportsTab] = useState<ReportsTab>("ledger");
  const [complianceLogFilter, setComplianceLogFilter] = useState<ComplianceLogFilter>("all");
  const ledgerSectionRef = useRef<HTMLDivElement>(null);
  const fiscalLogSectionRef = useRef<HTMLDivElement>(null);
  const praLogSectionRef = useRef<HTMLDivElement>(null);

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
    setLoading(true);
    const { from, to } = dateRange();
    const invoiceRange = invoiceReportRange();
    void Promise.all([
      fetchBillingLedger(invoiceRange).then(setLedger),
      fetchServiceRevenue(invoiceRange).then(setServiceRevenue),
      fetchFiscalLog(from, to).then(setFiscal),
      fetchProvincialLog(from, to).then(setProvincial),
    ]).finally(() => setLoading(false));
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
    if (navigation.reportsTab) {
      setReportsTab(navigation.reportsTab);
    } else if (navigation.scrollTo === "fiscal-log" || navigation.scrollTo === "pra-log") {
      setReportsTab("compliance");
      setComplianceLogFilter(navigation.scrollTo === "pra-log" ? "pra" : "fbr");
    } else if (navigation.scrollTo === "ledger") {
      setReportsTab("ledger");
    }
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
      toast.success("FBR retry queued", { description: row.invoiceNumber });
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

  const resetFilters = () => {
    setDateFrom("");
    setDateTo("");
    setInvoiceOutletId("");
    setLedgerSearch("");
    setLedgerPatientId("");
    setLedgerFailureFilter(null);
  };

  if (loading && ledger.length === 0 && serviceRevenue.length === 0) {
    return (
      <div className="space-y-6">
        <DateRangeFilterBar
          dateFrom={dateFrom}
          dateTo={dateTo}
          onDateFromChange={setDateFrom}
          onDateToChange={setDateTo}
          outletId={invoiceOutletId}
          onOutletChange={setInvoiceOutletId}
          outlets={outlets}
          onApply={() => reloadReports()}
          onReset={resetFilters}
        />
        <TableSkeleton columns={6} rows={8} />
        <TableSkeleton columns={11} rows={12} />
      </div>
    );
  }

  return (
    <div className="space-y-8">
      <PageHeader title="Reports" description="Ledger, compliance submission logs, and service revenue for your period." />
      <div className="space-y-2">
        <DateRangeFilterBar
          dateFrom={dateFrom}
          dateTo={dateTo}
          onDateFromChange={setDateFrom}
          onDateToChange={setDateTo}
          outletId={invoiceOutletId}
          onOutletChange={setInvoiceOutletId}
          outlets={outlets}
          onApply={() => reloadReports()}
          onReset={resetFilters}
        />
        <p className="text-xs text-muted-foreground px-1">
          Ledger and service revenue share invoice date and outlet. FBR/PRA logs use submission date (UTC) and are not
          filtered by outlet.
        </p>
      </div>
      <div className="flex flex-wrap gap-2 border-b pb-2">
        {REPORT_TABS.map((t) => (
          <Button
            key={t.id}
            type="button"
            size="sm"
            variant={reportsTab === t.id ? "default" : "ghost"}
            className={cn(reportsTab === t.id && "pointer-events-none")}
            onClick={() => setReportsTab(t.id)}
          >
            {t.label}
          </Button>
        ))}
      </div>
      {reportsTab === "services" ? (
      <Card>
        <CardHeader className="flex flex-row items-center justify-between gap-3 space-y-0">
          <CardTitle>Service-Wise Revenue</CardTitle>
          <Button type="button" size="sm" disabled={exporting !== null} onClick={() => void onExport("services")}>
            {exporting === "services" ? "Exporting…" : "Export CSV"}
          </Button>
        </CardHeader>
        <CardContent>
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Service</TableHead>
                <TableHead className="text-right">Qty</TableHead>
                <TableHead className="text-right">Invoices</TableHead>
                <TableHead className="text-right">Subtotal</TableHead>
                <TableHead className="text-right">Tax</TableHead>
                <TableHead className="text-right">Total</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {serviceRevenue.map((row) => (
                <TableRow key={row.serviceName}>
                  <TableCell>{row.serviceName}</TableCell>
                  <TableCell className="text-right">{row.quantity}</TableCell>
                  <TableCell className="text-right">{row.invoiceCount}</TableCell>
                  <TableCell className="text-right">{row.subtotal.toFixed(2)}</TableCell>
                  <TableCell className="text-right">{row.taxAmount.toFixed(2)}</TableCell>
                  <TableCell className="text-right">{row.grandTotal.toFixed(2)}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </CardContent>
      </Card>
      ) : null}
      {reportsTab === "ledger" ? (
      <div ref={ledgerSectionRef}>
      <Card>
        <CardHeader className="flex flex-row items-center justify-between gap-3 space-y-0">
          <CardTitle>Billing Ledger</CardTitle>
          <Button type="button" size="sm" disabled={exporting !== null} onClick={() => void onExport("ledger")}>
            {exporting === "ledger"
              ? "Exporting…"
              : ledgerExportIsFiltered
                ? "Export filtered CSV"
                : "Export CSV"}
          </Button>
        </CardHeader>
        <CardContent className="space-y-4">
        <div className="flex flex-wrap items-end gap-3">
          <div className="min-w-[200px] flex-1 space-y-1.5">
            <Label htmlFor="ledger-search">Search ledger</Label>
            <Input
              id="ledger-search"
              type="search"
              placeholder="Invoice, Patient, or MR# (Min 2 Chars)"
              value={ledgerSearch}
              onChange={(e) => setLedgerSearch(e.target.value)}
            />
          </div>
          {ledgerPatientId ? (
            <p className="text-sm text-muted-foreground">
              Patient filter active ({visibleLedger.length} row{visibleLedger.length === 1 ? "" : "s"}).{" "}
              <Button type="button" variant="link" className="h-auto p-0" onClick={() => setLedgerPatientId("")}>
                Clear patient filter
              </Button>
            </p>
          ) : null}
          {ledgerFailureFilter ? (
            <p className="text-sm text-muted-foreground">
              Filter:{" "}
              {ledgerFailureFilter === "fbr"
                ? "FBR failures"
                : ledgerFailureFilter === "fbr-pending"
                  ? "FBR pending"
                  : ledgerFailureFilter === "action-needed"
                    ? "Needs worker action"
                    : "PRA failures"}{" "}
              ({visibleLedger.length} row{visibleLedger.length === 1 ? "" : "s"}).{" "}
              <Button type="button" variant="link" className="h-auto p-0" onClick={() => setLedgerFailureFilter(null)}>
                Clear filter
              </Button>
            </p>
          ) : null}
        </div>
        <div className="overflow-x-auto">
          <Table className="min-w-[1040px]">
            <TableHeader>
              <TableRow>
                <TableHead>Date</TableHead>
                <TableHead>Invoice</TableHead>
                <TableHead>Outlet</TableHead>
                <TableHead>Patient</TableHead>
                <TableHead>MR#</TableHead>
                <TableHead className="text-right">Total</TableHead>
                <TableHead>FBR</TableHead>
                <TableHead>PRA</TableHead>
                <TableHead>Credits</TableHead>
                <TableHead>IRN</TableHead>
                <TableHead>Actions</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {visibleLedger.length === 0 && (ledgerFailureFilter || ledgerSearch.trim().length >= 2) ? (
                <TableRow>
                  <TableCell colSpan={11} className="text-muted-foreground">
                    No invoices match the current filters.
                  </TableCell>
                </TableRow>
              ) : null}
              {visibleLedger.map((r) => (
                <TableRow key={r.id}>
                  <TableCell>{r.invoiceDate}</TableCell>
                  <TableCell className="font-mono">{r.invoiceNumber}</TableCell>
                  <TableCell>{r.outletName}</TableCell>
                  <TableCell>{r.patientName}</TableCell>
                  <TableCell>
                    {onBillPatient ? (
                      <Button
                        type="button"
                        variant="link"
                        className="h-auto p-0"
                        title="Bill this patient"
                        onClick={() => onBillFromLedger(r)}
                        disabled={billingPatientId === r.patientId}
                      >
                        {billingPatientId === r.patientId ? "…" : r.mrNumber}
                      </Button>
                    ) : (
                      r.mrNumber
                    )}
                  </TableCell>
                  <TableCell className="text-right">{r.grandTotal.toFixed(2)}</TableCell>
                  <TableCell>
                    <Badge variant={fbrStatusVariant(r.fiscalStatus)} className="mb-1">
                      Inv: {FBR_LABEL[r.fiscalStatus] ?? r.fiscalStatus}
                    </Badge>
                    {r.creditNoteCount > 0 && r.latestCreditNoteFiscalStatus != null ? (
                      <Badge variant={fbrStatusVariant(r.latestCreditNoteFiscalStatus)} className="block w-fit">
                        Cr: {FBR_LABEL[r.latestCreditNoteFiscalStatus] ?? r.latestCreditNoteFiscalStatus}
                      </Badge>
                    ) : null}
                  </TableCell>
                  <TableCell>
                    <span className="text-sm">Inv: {praLedgerLabel(r)}</span>
                    {r.creditNoteCount > 0 ? (
                      <span className="block text-xs text-muted-foreground">Cr: {praCreditLedgerLabel(r)}</span>
                    ) : null}
                  </TableCell>
                  <TableCell>
                    {r.creditNoteCount === 0
                      ? "—"
                      : `${r.creditNoteCount} · Rs ${r.totalCreditedGrandTotal.toFixed(2)}${r.canIssueMoreCredit ? " · partial" : ""}`}
                  </TableCell>
                  <TableCell className="font-mono text-xs">{r.fbrIrn ?? "—"}</TableCell>
                  <TableCell>
                    <div className="flex flex-wrap gap-1">
                      <Button type="button" size="sm" variant="outline" onClick={() => setViewBillingId(r.id)}>
                        View
                      </Button>
                      {onBillPatient ? (
                        <Button
                          type="button"
                          size="sm"
                          variant="ghost"
                          disabled={billingPatientId === r.patientId}
                          onClick={() => onBillFromLedger(r)}
                        >
                          {billingPatientId === r.patientId ? "Opening…" : "Bill"}
                        </Button>
                      ) : null}
                      {r.fiscalStatus === 3 ? (
                        <Button
                          type="button"
                          size="sm"
                          variant="ghost"
                          disabled={retryingFbrId === r.id}
                          onClick={() => void onRetryFbr(r)}
                        >
                          {retryingFbrId === r.id ? "Queueing…" : "Retry FBR"}
                        </Button>
                      ) : null}
                      {r.latestCreditNoteFiscalStatus === 3 ? (
                        <Button
                          type="button"
                          size="sm"
                          variant="ghost"
                          disabled={retryingFbrId === r.id}
                          onClick={() => void onRetryLedgerCreditFbr(r)}
                        >
                          {retryingFbrId === r.id ? "Queueing…" : "Retry credit FBR"}
                        </Button>
                      ) : null}
                      {r.invoicePraFailed === true ? (
                        <Button
                          type="button"
                          size="sm"
                          variant="ghost"
                          disabled={retryingPraId === r.id}
                          onClick={() => void onRetryLedgerPra(r)}
                        >
                          {retryingPraId === r.id ? "Queueing…" : "Retry PRA"}
                        </Button>
                      ) : null}
                      {r.creditNotePraFailed === true ? (
                        <Button
                          type="button"
                          size="sm"
                          variant="ghost"
                          disabled={retryingPraId === r.id}
                          onClick={() => void onRetryLedgerCreditPra(r)}
                        >
                          {retryingPraId === r.id ? "Queueing…" : "Retry credit PRA"}
                        </Button>
                      ) : null}
                    </div>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </div>
        {retryError ? (
          <Alert variant="destructive">
            <AlertDescription>{retryError}</AlertDescription>
          </Alert>
        ) : null}
        <p className="text-xs text-muted-foreground">
          Retry actions re-queue <code>FiscalPost</code>, <code>FiscalCreditPost</code>, <code>ProvincialPost</code>, or{" "}
          <code>ProvincialCreditPost</code>; run MedTax.Workers to process them. See{" "}
          <code>docs/operations/FBR_PRA_RETRIES.md</code>.
        </p>
        </CardContent>
      </Card>
      </div>
      ) : null}
      {reportsTab === "compliance" ? (
      <>
      <div className="flex flex-wrap gap-2">
        {(["all", "fbr", "pra"] as const).map((f) => (
          <Button
            key={f}
            type="button"
            size="sm"
            variant={complianceLogFilter === f ? "secondary" : "outline"}
            onClick={() => setComplianceLogFilter(f)}
          >
            {f === "all" ? "All logs" : f === "fbr" ? "FBR" : "PRA"}
          </Button>
        ))}
      </div>
      {(complianceLogFilter === "all" || complianceLogFilter === "fbr") ? (
      <div ref={fiscalLogSectionRef}>
      <Card className="border-fbr-border bg-fbr/30">
        <CardHeader className="flex flex-row flex-wrap items-center justify-between gap-3 space-y-0">
          <CardTitle className="text-fbr-foreground">FBR Submission Log</CardTitle>
          <div className="flex flex-wrap items-center gap-3">
          <label className="flex items-center gap-2 text-sm">
            <input
              type="checkbox"
              checked={fiscalLogFailuresOnly}
              onChange={(e) => setFiscalLogFailuresOnly(e.target.checked)}
            />
            Failures only
          </label>
          <Button type="button" size="sm" disabled={exporting !== null} onClick={() => void onExport("fiscal")}>
            {exporting === "fiscal"
              ? "Exporting…"
              : fiscalLogFailuresOnly
                ? "Export failures CSV"
                : "Export CSV"}
          </Button>
          </div>
        </CardHeader>
        <CardContent>
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Invoice</TableHead>
              <TableHead>Status</TableHead>
              <TableHead>IRN / error</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {visibleFiscal.length === 0 && fiscalLogFailuresOnly ? (
              <TableRow>
                <TableCell colSpan={3} className="text-muted-foreground">
                  No failed submissions in this date range.
                </TableCell>
              </TableRow>
            ) : null}
            {visibleFiscal.map((r, i) => (
              <TableRow key={`${r.invoiceNumber}-${i}`}>
                <TableCell className="font-mono">{r.invoiceNumber}</TableCell>
                <TableCell>
                  <Badge variant={r.success ? "success" : "destructive"}>{r.success ? "Posted" : "Failed"}</Badge>
                </TableCell>
                <TableCell className="max-w-md truncate text-sm">{r.irn ?? r.errorMessage ?? "—"}</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
        </CardContent>
      </Card>
      </div>
      ) : null}
      {(complianceLogFilter === "all" || complianceLogFilter === "pra") ? (
      <div ref={praLogSectionRef}>
      <Card className="border-pra-border bg-pra/30">
        <CardHeader className="flex flex-row flex-wrap items-center justify-between gap-3 space-y-0">
          <CardTitle className="text-pra-foreground">PRA (Punjab) Submission Log</CardTitle>
          <div className="flex flex-wrap items-center gap-3">
            <label className="flex items-center gap-2 text-sm">
              <input
                type="checkbox"
                checked={praLogFailuresOnly}
                onChange={(e) => setPraLogFailuresOnly(e.target.checked)}
              />
              Failures only
            </label>
            <Button type="button" size="sm" disabled={exporting !== null} onClick={() => void onExport("pra")}>
              {exporting === "pra"
                ? "Exporting…"
                : praLogFailuresOnly
                  ? "Export failures CSV"
                  : "Export CSV"}
            </Button>
          </div>
        </CardHeader>
        <CardContent className="space-y-3">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Invoice</TableHead>
              <TableHead>Rail</TableHead>
              <TableHead>Status</TableHead>
              <TableHead>Reference / error</TableHead>
              <TableHead>Actions</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {visibleProvincial.map((r, i) => (
              <TableRow key={`${r.invoiceNumber}-${i}`}>
                <TableCell className="font-mono">{r.invoiceNumber}</TableCell>
                <TableCell>{r.rail}</TableCell>
                <TableCell>
                  <Badge variant={r.success ? "success" : "destructive"}>{r.success ? "Posted" : "Failed"}</Badge>
                </TableCell>
                <TableCell className="max-w-md truncate text-sm">{r.referenceNo ?? r.errorMessage ?? "—"}</TableCell>
                <TableCell>
                  {!r.success ? (
                    <Button
                      type="button"
                      size="sm"
                      variant="ghost"
                      disabled={retryingPraId === r.billingId}
                      onClick={() => void onRetryPra(r)}
                    >
                      {retryingPraId === r.billingId ? "Queueing…" : "Retry PRA"}
                    </Button>
                  ) : (
                    "—"
                  )}
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
        <p className="text-xs text-muted-foreground">
          Retry re-queues <code>ProvincialPost</code> or <code>ProvincialCreditPost</code> when the latest attempt failed;
          run Workers to process it.
        </p>
        </CardContent>
      </Card>
      </div>
      ) : null}
      </>
      ) : null}

      {viewBillingId && (
        <InvoiceDetailModal billingId={viewBillingId} onClose={() => setViewBillingId(null)} />
      )}
    </div>
  );
}