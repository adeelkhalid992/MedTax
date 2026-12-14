import { CollapsibleSection } from "@/components/CollapsibleSection";
import type { Patient } from "@/features/patients/api";
import { DraftInvoicesPanel } from "./DraftInvoicesPanel";
import { InvoiceLookupPanel } from "./InvoiceLookupPanel";
import { RecentInvoicesList, recentInvoicesPanelDescription } from "./RecentInvoicesList";

type BillingInvoiceSidePanelsProps = {
  outletId: string;
  recentRefreshToken?: number;
  draftRefreshToken?: number;
  onOpenInvoice: (billingId: string) => void;
  onBillPatient?: (patient: Patient) => void;
};

export function BillingInvoiceSidePanels({
  outletId,
  recentRefreshToken = 0,
  draftRefreshToken = 0,
  onOpenInvoice,
  onBillPatient,
}: BillingInvoiceSidePanelsProps) {
  return (
    <div className="grid gap-4 lg:grid-cols-2 xl:grid-cols-3 lg:items-start">
      <CollapsibleSection
        className="min-w-0 shadow-sm"
        title="Recent invoices (7 days)"
        description={recentInvoicesPanelDescription(outletId)}
        defaultOpen={false}
      >
        <RecentInvoicesList
          outletId={outletId}
          refreshToken={recentRefreshToken}
          onOpenInvoice={onOpenInvoice}
          onBillPatient={onBillPatient}
        />
      </CollapsibleSection>

      <CollapsibleSection
        className="min-w-0 shadow-sm lg:col-span-2 xl:col-span-1"
        title="Draft invoices"
        description="Saved but not submitted to FBR. Click a row to continue editing."
        defaultOpen={false}
      >
        <DraftInvoicesPanel
          outletId={outletId}
          refreshToken={draftRefreshToken}
          onOpenDraft={onOpenInvoice}
        />
      </CollapsibleSection>

      <CollapsibleSection
        className="min-w-0 shadow-sm lg:col-span-2 xl:col-span-1"
        title="Look up invoice by number"
        description="Search updates as you type; click a row to open the invoice."
        defaultOpen={false}
      >
        <InvoiceLookupPanel onOpenInvoice={onOpenInvoice} />
      </CollapsibleSection>
    </div>
  );
}