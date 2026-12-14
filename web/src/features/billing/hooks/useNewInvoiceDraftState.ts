import { useCallback, useEffect, useState } from "react";
import { toast } from "sonner";
import { getPatient, type Patient } from "@/features/patients/api";
import { FIELD_LIMITS } from "@/lib/validation/fieldLimits";
import {
  deleteBillingDraft,
  finalizeBilling,
  getBillingDetail,
  saveBillingDraft,
  updateBillingDraft,
  type BillingLineInput,
} from "../api";
import { INVOICE_LIFECYCLE_DRAFT } from "../constants/invoiceLifecycle";
import type { ServiceLineDraft } from "../types/serviceLineDraft";
import { billingDetailToServiceLines } from "../utils/detailToServiceLines";
import { parseBillingDraftIdFromLocation, writeBillingDraftIdToUrl } from "../utils/billingDraftUrl";
import { emptyServiceLine } from "../utils/emptyServiceLine";

type DraftStateArgs = {
  outletId: string;
  setSelected: (p: Patient | null) => void;
  setLines: (lines: ServiceLineDraft[]) => void;
  numericLines: BillingLineInput[];
  selected: Patient | null;
  fbrRequired: boolean;
  praApplicable: boolean;
  submitToFbr: boolean;
  submitToProvincial: boolean;
  onDraftListRefresh: () => void;
  onRecentRefresh: () => void;
  resetFormAfterSuccess: () => void;
};

export function useNewInvoiceDraftState({
  outletId,
  setSelected,
  setLines,
  numericLines,
  selected,
  fbrRequired,
  praApplicable,
  submitToFbr,
  submitToProvincial,
  onDraftListRefresh,
  onRecentRefresh,
  resetFormAfterSuccess,
}: DraftStateArgs) {
  const [draftBillingId, setDraftBillingId] = useState<string | null>(null);
  const [draftInvoiceNumber, setDraftInvoiceNumber] = useState<string | null>(null);
  const [draftRowVersion, setDraftRowVersion] = useState<string | null>(null);
  const [isDirty, setIsDirty] = useState(false);
  const [draftBusy, setDraftBusy] = useState(false);

  const markDirty = useCallback(() => setIsDirty(true), []);

  useEffect(() => {
    if (!isDirty) return;
    const onBeforeUnload = (e: BeforeUnloadEvent) => {
      e.preventDefault();
    };
    window.addEventListener("beforeunload", onBeforeUnload);
    return () => window.removeEventListener("beforeunload", onBeforeUnload);
  }, [isDirty]);

  const applyDraftDetail = useCallback(
    async (detail: Awaited<ReturnType<typeof getBillingDetail>>) => {
      const patient = await getPatient(detail.patientId);
      setSelected(patient);
      setLines(billingDetailToServiceLines(detail));
      setDraftBillingId(detail.id);
      setDraftInvoiceNumber(detail.invoiceNumber);
      setDraftRowVersion(detail.rowVersion ?? null);
      writeBillingDraftIdToUrl(detail.id);
      setIsDirty(false);
    },
    [setLines, setSelected],
  );

  const loadDraftById = useCallback(
    async (id: string) => {
      try {
        const detail = await getBillingDetail(id);
        if (detail.lifecycleStatus !== INVOICE_LIFECYCLE_DRAFT) {
          return { kind: "finalized" as const, id };
        }
        await applyDraftDetail(detail);
        return { kind: "draft" as const, id };
      } catch {
        toast.error("Draft no longer exists");
        clearDraftEditing();
        return { kind: "missing" as const };
      }
    },
    [applyDraftDetail],
  );

  useEffect(() => {
    const id = parseBillingDraftIdFromLocation();
    if (!id || draftBillingId === id) return;
    void loadDraftById(id);
    // eslint-disable-next-line react-hooks/exhaustive-deps -- only on mount / URL draft id
  }, []);

  function clearDraftEditing() {
    setDraftBillingId(null);
    setDraftInvoiceNumber(null);
    setDraftRowVersion(null);
    setIsDirty(false);
    writeBillingDraftIdToUrl(null);
    setLines([emptyServiceLine()]);
    setSelected(null);
  }

  function validateLines(): string | null {
    if (!selected) return "Select a patient";
    if (numericLines.length === 0) return "Add at least one service line";
    for (const line of numericLines) {
      if (line.rate < 0 || line.rate > FIELD_LIMITS.maxFee) return "Invalid fee on a line";
    }
    return null;
  }

  async function saveDraft(): Promise<boolean> {
    const validationError = validateLines();
    if (validationError) {
      toast.error(validationError);
      return false;
    }
    setDraftBusy(true);
    try {
      const billing = draftBillingId
        ? await updateBillingDraft(
            draftBillingId,
            selected!.id,
            numericLines,
            draftRowVersion ?? "",
            outletId,
          )
        : await saveBillingDraft(selected!.id, numericLines, outletId);
      setDraftBillingId(billing.id);
      setDraftInvoiceNumber(billing.invoiceNumber);
      const detail = await getBillingDetail(billing.id);
      setDraftRowVersion(detail.rowVersion ?? null);
      writeBillingDraftIdToUrl(billing.id);
      setIsDirty(false);
      onDraftListRefresh();
      toast.success("Draft saved", { description: billing.invoiceNumber });
      return true;
    } catch (err) {
      const message = err instanceof Error ? err.message : "";
      if (message.includes("draft_concurrency_conflict")) {
        toast.error("Draft was modified", {
          description: "Reload to get the latest version.",
          action: {
            label: "Reload",
            onClick: () => {
              if (draftBillingId) void loadDraftById(draftBillingId);
            },
          },
        });
      } else {
        toast.error("Could not save draft");
      }
      return false;
    } finally {
      setDraftBusy(false);
    }
  }

  async function deleteDraft(): Promise<boolean> {
    if (!draftBillingId) return false;
    setDraftBusy(true);
    try {
      await deleteBillingDraft(draftBillingId);
      toast.success("Draft deleted");
      clearDraftEditing();
      onDraftListRefresh();
      return true;
    } catch {
      toast.error("Could not delete draft");
      return false;
    } finally {
      setDraftBusy(false);
    }
  }

  async function finalizeDraftInvoice(openPrint: boolean): Promise<{
    ok: boolean;
    billingId?: string;
    openPrint?: boolean;
  }> {
    const validationError = validateLines();
    if (validationError) return { ok: false };

    setDraftBusy(true);
    try {
      let id = draftBillingId;
      if (!id) {
        const saved = await saveBillingDraft(selected!.id, numericLines, outletId);
        id = saved.id;
        setDraftBillingId(saved.id);
        setDraftInvoiceNumber(saved.invoiceNumber);
        const detail = await getBillingDetail(saved.id);
        setDraftRowVersion(detail.rowVersion ?? null);
      } else if (isDirty) {
        await updateBillingDraft(id, selected!.id, numericLines, draftRowVersion ?? "", outletId);
      }

      const billing = await finalizeBilling(id, {
        submitToFbr: fbrRequired && submitToFbr,
        submitToProvincial: praApplicable && submitToProvincial,
      });
      clearDraftEditing();
      onRecentRefresh();
      onDraftListRefresh();
      resetFormAfterSuccess();
      toast.success("Invoice created", { description: billing.invoiceNumber });
      return { ok: true, billingId: billing.id, openPrint };
    } catch {
      toast.error("Could not finalize invoice");
      return { ok: false };
    } finally {
      setDraftBusy(false);
    }
  }

  async function openInvoiceById(id: string) {
    const result = await loadDraftById(id);
    if (result.kind === "finalized") {
      return id;
    }
    if (result.kind === "draft") {
      document.getElementById("new-invoice-form")?.scrollIntoView({ behavior: "smooth", block: "start" });
    }
    return null;
  }

  return {
    draftBillingId,
    draftInvoiceNumber,
    isDirty,
    markDirty,
    draftBusy,
    saveDraft,
    deleteDraft,
    finalizeDraftInvoice,
    openInvoiceById,
    clearDraftEditing,
  };
}