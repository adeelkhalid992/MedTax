import { useEffect, useMemo, useRef, useState } from "react";
import { toast } from "sonner";
import type { CatalogService } from "@/features/catalog/api";
import { fetchCatalogServices } from "@/features/catalog/api";
import { fetchTenantOutlets, getBillingOutletId, setBillingOutletId, type TenantOutlet } from "@/features/outlets/api";
import type { Patient } from "@/features/patients/api";
import { FIELD_LIMITS } from "@/lib/validation/fieldLimits";
import { createBilling, getBilling } from "../api";
import { useNewInvoiceDraftState } from "./useNewInvoiceDraftState";
import { computeBillingTotals, requiresFbrPosting } from "../lib/billingCalculations";
import type { CreatedInvoiceSummary, NewInvoicePageProps } from "../types/newInvoicePage";
import type { ServiceLineDraft } from "../types/serviceLineDraft";
import { emptyServiceLine } from "../utils/emptyServiceLine";

export function useNewInvoicePage({
  prefill = null,
  onPrefillConsumed,
  printRequestNonce = 0,
}: Pick<NewInvoicePageProps, "prefill" | "onPrefillConsumed" | "printRequestNonce">) {
  const patientInputRef = useRef<HTMLInputElement>(null);

  const [selected, setSelected] = useState<Patient | null>(null);
  const [catalog, setCatalog] = useState<CatalogService[]>([]);
  const [catalogLoading, setCatalogLoading] = useState(true);
  const [lines, setLines] = useState<ServiceLineDraft[]>([emptyServiceLine()]);
  const [outlets, setOutlets] = useState<TenantOutlet[]>([]);
  const [outletId, setOutletId] = useState(() => getBillingOutletId());
  const [submitToFbr, setSubmitToFbr] = useState(true);
  const [submitToProvincial, setSubmitToProvincial] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [createdId, setCreatedId] = useState<string | null>(null);
  const [showReceipt, setShowReceipt] = useState(false);
  const [recentRefresh, setRecentRefresh] = useState(0);
  const [draftRefresh, setDraftRefresh] = useState(0);
  const [browseInvoiceId, setBrowseInvoiceId] = useState<string | null>(null);
  const [registerOpen, setRegisterOpen] = useState(false);
  const [registerPrefillName, setRegisterPrefillName] = useState("");
  const [result, setResult] = useState<CreatedInvoiceSummary | null>(null);

  useEffect(() => {
    void fetchCatalogServices()
      .then(setCatalog)
      .catch(() => setCatalog([]))
      .finally(() => setCatalogLoading(false));
    void fetchTenantOutlets()
      .then((list) => {
        setOutlets(list);
        const current = getBillingOutletId();
        if (list.length > 0 && !list.some((o) => o.id === current)) {
          setOutletId(list[0].id);
          setBillingOutletId(list[0].id);
        }
      })
      .catch(() => setOutlets([]));
  }, []);

  useEffect(() => {
    if (!printRequestNonce || !createdId) return;
    setShowReceipt(true);
  }, [printRequestNonce, createdId]);

  useEffect(() => {
    if (!prefill) return;
    setSelected(prefill.patient);
    setError("");
    setResult(null);
    onPrefillConsumed?.();
    document.getElementById("new-invoice-form")?.scrollIntoView({ behavior: "smooth", block: "start" });
    window.requestAnimationFrame(() => patientInputRef.current?.focus());
  }, [prefill?.nonce, onPrefillConsumed, prefill]);

  const numericLines = useMemo(
    () =>
      lines
        .filter((l) => l.description.trim())
        .map((l) => ({
          description: l.description.trim(),
          quantity: Math.max(1, l.quantity),
          rate: Number.parseFloat(l.rate) || 0,
          hsCode: l.hsCode,
          lineType: l.lineType,
        })),
    [lines],
  );

  const totals = useMemo(
    () =>
      selected
        ? computeBillingTotals(numericLines, selected.province)
        : { subtotal: 0, tax: 0, grandTotal: 0 },
    [numericLines, selected],
  );

  const fbrRequired = requiresFbrPosting(totals.grandTotal);
  const praApplicable = totals.tax > 0 && selected?.province.toLowerCase() === "punjab";
  const praRatePercent = selected ? (selected.province.toLowerCase() === "punjab" ? 16 : 0) : 0;

  function resetForNextInvoice() {
    setSelected(null);
    setLines([emptyServiceLine()]);
    setError("");
    window.requestAnimationFrame(() => patientInputRef.current?.focus());
  }

  const draft = useNewInvoiceDraftState({
    outletId,
    setSelected,
    setLines,
    numericLines,
    selected,
    fbrRequired,
    praApplicable,
    submitToFbr,
    submitToProvincial,
    onDraftListRefresh: () => setDraftRefresh((n) => n + 1),
    onRecentRefresh: () => setRecentRefresh((n) => n + 1),
    resetFormAfterSuccess: () => resetForNextInvoice(),
  });

  useEffect(() => {
    if (!fbrRequired) setSubmitToFbr(false);
  }, [fbrRequired]);

  useEffect(() => {
    if (!createdId || !result || result.fiscalStatus !== 1 || !submitToFbr) return;
    let attempts = 0;
    const timer = window.setInterval(() => {
      attempts += 1;
      void getBilling(createdId)
        .then((b) => {
          if (b.fiscalStatus !== 1) {
            setResult({ invoiceNumber: b.invoiceNumber, fiscalStatus: b.fiscalStatus, fbrIrn: b.fbrIrn });
            window.clearInterval(timer);
          }
        })
        .catch(() => {});
      if (attempts >= 24) window.clearInterval(timer);
    }, 2500);
    return () => window.clearInterval(timer);
  }, [createdId, result, submitToFbr]);

  function updateLine(index: number, patch: Partial<ServiceLineDraft>) {
    draft.markDirty();
    setLines((prev) => prev.map((row, i) => (i === index ? { ...row, ...patch } : row)));
  }

  function applyCatalogToLine(index: number, serviceId: string) {
    if (!serviceId) {
      updateLine(index, { catalogServiceId: "" });
      return;
    }
    const item = catalog.find((s) => s.id === serviceId);
    if (!item) return;
    updateLine(index, {
      catalogServiceId: serviceId,
      description: item.name,
      rate: String(item.defaultRate),
      hsCode: item.hsCode,
      lineType: item.lineType,
    });
  }

  function addLine() {
    setLines((prev) => [...prev, emptyServiceLine()]);
  }

  function removeLine(index: number) {
    setLines((prev) => (prev.length <= 1 ? prev : prev.filter((_, i) => i !== index)));
  }

  function changeOutlet(nextOutletId: string) {
    draft.markDirty();
    setOutletId(nextOutletId);
    setBillingOutletId(nextOutletId);
  }

  function selectPatient(patient: Patient | null) {
    draft.markDirty();
    setSelected(patient);
  }

  function openRegister(prefillName = "") {
    setRegisterPrefillName(prefillName);
    setRegisterOpen(true);
  }

  function closeBrowseInvoice() {
    setBrowseInvoiceId(null);
    setRecentRefresh((n) => n + 1);
  }

  async function submitInvoice(openPrint: boolean) {
    setError("");
    if (draft.draftBillingId) {
      setBusy(true);
      const outcome = await draft.finalizeDraftInvoice(openPrint);
      setBusy(false);
      if (!outcome.ok || !outcome.billingId) return;
      const billing = await getBilling(outcome.billingId);
      setCreatedId(billing.id);
      setResult({
        invoiceNumber: billing.invoiceNumber,
        fiscalStatus: billing.fiscalStatus,
        fbrIrn: billing.fbrIrn,
      });
      if (openPrint) setShowReceipt(true);
      return;
    }

    if (!selected) {
      setError("Select a patient");
      return;
    }
    if (numericLines.length === 0) {
      setError("Add at least one service line");
      return;
    }
    for (const line of numericLines) {
      if (line.rate < 0 || line.rate > FIELD_LIMITS.maxFee) {
        setError("Invalid fee on a line");
        return;
      }
    }
    setBusy(true);
    try {
      const billing = await createBilling(selected.id, numericLines, {
        outletId,
        submitToFbr: fbrRequired && submitToFbr,
        submitToProvincial: praApplicable && submitToProvincial,
      });
      setCreatedId(billing.id);
      setResult({
        invoiceNumber: billing.invoiceNumber,
        fiscalStatus: billing.fiscalStatus,
        fbrIrn: billing.fbrIrn,
      });
      setRecentRefresh((n) => n + 1);
      toast.success("Invoice created", { description: billing.invoiceNumber });
      resetForNextInvoice();
      if (openPrint) setShowReceipt(true);
    } catch {
      setError("Could not create billing");
      toast.error("Could not create billing");
    } finally {
      setBusy(false);
    }
  }

  async function openInvoiceById(id: string) {
    const finalizedId = await draft.openInvoiceById(id);
    if (finalizedId) setBrowseInvoiceId(finalizedId);
  }

  return {
    patientInputRef,
    selected,
    setSelected: selectPatient,
    catalog,
    catalogLoading,
    lines,
    outlets,
    outletId,
    changeOutlet,
    submitToFbr,
    setSubmitToFbr,
    submitToProvincial,
    setSubmitToProvincial,
    busy: busy || draft.draftBusy,
    error,
    createdId,
    showReceipt,
    setShowReceipt,
    browseInvoiceId,
    setBrowseInvoiceId,
    recentRefresh,
    draftRefresh,
    draftBillingId: draft.draftBillingId,
    draftInvoiceNumber: draft.draftInvoiceNumber,
    saveDraft: draft.saveDraft,
    deleteDraft: draft.deleteDraft,
    openInvoiceById,
    registerOpen,
    setRegisterOpen,
    registerPrefillName,
    result,
    totals,
    fbrRequired,
    praApplicable,
    praRatePercent,
    updateLine,
    applyCatalogToLine,
    addLine,
    removeLine,
    openRegister,
    submitInvoice,
    submitToFbrFlag: submitToFbr,
    closeBrowseInvoice,
  };
}