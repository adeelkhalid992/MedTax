import { useRef } from "react";
import { BillingFormSkeleton } from "@/components/skeletons/BillingFormSkeleton";
import { PatientRegisterSheet } from "@/features/patients/components/PatientRegisterSheet";
import { useNewInvoicePage } from "../hooks/useNewInvoicePage";
import type { NewInvoicePageProps } from "../types/newInvoicePage";
import { BillingCreatedBanner } from "./BillingCreatedBanner";
import { BillingPageHeader } from "./BillingPageHeader";
import { BillingPatientStep } from "./BillingPatientStep";
import { BillingReviewPanel } from "./BillingReviewPanel";
import { BillingServiceLinesStep } from "./BillingServiceLinesStep";
import { BillingSubmitActions } from "./BillingSubmitActions";
import { InvoiceDetailModal } from "./InvoiceDetailModal";
import { BillingInvoiceSidePanels } from "./BillingInvoiceSidePanels";

export function NewInvoicePage({
  prefill = null,
  onPrefillConsumed,
  onBillPatient,
  printRequestNonce = 0,
}: NewInvoicePageProps = {}) {
  const registerTriggerRef = useRef<HTMLButtonElement>(null);
  const page = useNewInvoicePage({ prefill, onPrefillConsumed, printRequestNonce });

  if (page.catalogLoading && page.catalog.length === 0) {
    return <BillingFormSkeleton />;
  }

  const waitingForWorker =
    Boolean(page.submitToFbrFlag && page.result?.fiscalStatus === 1);

  return (
    <div className="flex w-full flex-col gap-6">
      <BillingPageHeader
        outlets={page.outlets}
        outletId={page.outletId}
        onOutletChange={page.changeOutlet}
        onRegisterPatient={() => page.openRegister("")}
        registerButtonRef={registerTriggerRef}
      />

      <PatientRegisterSheet
        open={page.registerOpen}
        onOpenChange={page.setRegisterOpen}
        initialName={page.registerPrefillName}
        returnFocusRef={registerTriggerRef}
        onRegistered={(p) => page.setSelected(p)}
      />

      <form
        id="new-invoice-form"
        className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_minmax(280px,340px)] lg:grid-rows-[auto_auto_auto]"
        onSubmit={(e) => {
          e.preventDefault();
          void page.submitInvoice(false);
        }}
      >
        <div className="min-w-0 lg:col-start-1 lg:row-start-1">
          <BillingPatientStep
            selected={page.selected}
            onSelect={page.setSelected}
            patientInputRef={page.patientInputRef}
            onRequestRegisterDialog={page.openRegister}
          />
        </div>

        <div className="min-w-0 lg:col-start-1 lg:row-start-2">
          <BillingServiceLinesStep
            lines={page.lines}
            catalog={page.catalog}
            onUpdateLine={page.updateLine}
            onApplyCatalog={page.applyCatalogToLine}
            onAddLine={page.addLine}
            onRemoveLine={page.removeLine}
          />
        </div>

        <aside className="min-h-0 min-w-0 lg:col-start-2 lg:row-start-1 lg:row-span-2 lg:flex lg:flex-col">
          <div className="min-h-0 flex-1 overflow-y-auto lg:sticky lg:top-6">
            <BillingReviewPanel
              subtotal={page.totals.subtotal}
              tax={page.totals.tax}
              grandTotal={page.totals.grandTotal}
              praRatePercent={page.praRatePercent}
              fbrRequired={page.fbrRequired}
              praApplicable={page.praApplicable}
              submitToFbr={page.submitToFbr}
              submitToProvincial={page.submitToProvincial}
              onSubmitToFbrChange={page.setSubmitToFbr}
              onSubmitToProvincialChange={page.setSubmitToProvincial}
              draftInvoiceNumber={page.draftInvoiceNumber}
            />
          </div>
        </aside>

        <div className="min-w-0 lg:col-start-1 lg:row-start-3">
          <BillingSubmitActions
            busy={page.busy}
            error={page.error}
            editingDraft={Boolean(page.draftBillingId)}
            onSaveDraft={() => void page.saveDraft()}
            onDeleteDraft={() => void page.deleteDraft()}
            onCreateAndPrint={() => void page.submitInvoice(true)}
          />
        </div>
      </form>

      {page.result && page.createdId ? (
        <BillingCreatedBanner
          result={page.result}
          waitingForWorker={waitingForWorker}
          onViewReceipt={() => page.setShowReceipt(true)}
        />
      ) : null}

      <BillingInvoiceSidePanels
        outletId={page.outletId}
        recentRefreshToken={page.recentRefresh}
        draftRefreshToken={page.draftRefresh}
        onOpenInvoice={(id) => void page.openInvoiceById(id)}
        onBillPatient={onBillPatient}
      />

      {page.showReceipt && page.createdId ? (
        <InvoiceDetailModal billingId={page.createdId} onClose={() => page.setShowReceipt(false)} />
      ) : null}
      {page.browseInvoiceId ? (
        <InvoiceDetailModal billingId={page.browseInvoiceId} onClose={page.closeBrowseInvoice} />
      ) : null}
    </div>
  );
}

/** @deprecated Use {@link NewInvoicePage}. Kept for gradual import migration. */
export const BillingEntryForm = NewInvoicePage;