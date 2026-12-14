import { toUiLabel } from "@/lib/text/uiLabelCase";
import { FIELD_LIMITS, FORM_HINTS } from "@/lib/validation/fieldLimits";
import { cn } from "@/lib/utils";
import { formatBillingMoney } from "../utils/formatBillingMoney";
import { BillingStepCard } from "./BillingStepCard";

type BillingReviewPanelProps = {
  subtotal: number;
  tax: number;
  grandTotal: number;
  praRatePercent: number;
  fbrRequired: boolean;
  praApplicable: boolean;
  submitToFbr: boolean;
  submitToProvincial: boolean;
  onSubmitToFbrChange: (value: boolean) => void;
  onSubmitToProvincialChange: (value: boolean) => void;
  draftInvoiceNumber?: string | null;
  className?: string;
};

export function BillingReviewPanel({
  subtotal,
  tax,
  grandTotal,
  praRatePercent,
  fbrRequired,
  praApplicable,
  submitToFbr,
  submitToProvincial,
  onSubmitToFbrChange,
  onSubmitToProvincialChange,
  draftInvoiceNumber,
  className,
}: BillingReviewPanelProps) {
  return (
    <BillingStepCard
      step={3}
      title="Invoice preview"
      description="Totals update as you add service lines."
      contentClassName="gap-4"
      className={cn("h-full", className)}
    >
      {draftInvoiceNumber ? (
        <p className="rounded-md border border-dashed bg-muted/40 px-3 py-2 text-sm text-muted-foreground">
          Editing draft <span className="font-mono text-foreground">{draftInvoiceNumber}</span>. FBR and PRA
          run when you create the invoice.
        </p>
      ) : null}
      <dl className="space-y-2 text-sm">
        <div className="flex justify-between gap-4">
          <dt className="text-muted-foreground">{toUiLabel("Subtotal")}</dt>
          <dd className="tabular-nums">{formatBillingMoney(subtotal)}</dd>
        </div>
        {praRatePercent > 0 ? (
          <div className="flex justify-between gap-4">
            <dt className="text-muted-foreground">PRA tax ({praRatePercent}%)</dt>
            <dd className="tabular-nums">{formatBillingMoney(tax)}</dd>
          </div>
        ) : tax > 0 ? (
          <div className="flex justify-between gap-4">
            <dt className="text-muted-foreground">{toUiLabel("Tax")}</dt>
            <dd className="tabular-nums">{formatBillingMoney(tax)}</dd>
          </div>
        ) : null}
        <div className="flex justify-between gap-4 border-t pt-2 text-base font-semibold">
          <dt>{toUiLabel("Grand total")}</dt>
          <dd className="tabular-nums">{formatBillingMoney(grandTotal)}</dd>
        </div>
      </dl>

      {fbrRequired ? (
        <div className="rounded-lg border border-primary/20 bg-primary/5 px-3 py-2.5 text-sm text-foreground">
          At or above the FBR threshold. This invoice will be queued for FBR posting after billing.
        </div>
      ) : (
        <p className="text-xs text-muted-foreground">
          Below FBR threshold (Rs {FIELD_LIMITS.minFeeForFbr}). {FORM_HINTS.fee}
        </p>
      )}

      {fbrRequired ? (
        <label className="flex cursor-pointer items-center gap-2 text-sm">
          <input
            type="checkbox"
            className="size-4 rounded border-input"
            checked={submitToFbr}
            onChange={(e) => onSubmitToFbrChange(e.target.checked)}
          />
          {toUiLabel("Queue FBR submission (requires Workers running)")}
        </label>
      ) : null}

      {praApplicable ? (
        <label className="flex cursor-pointer items-center gap-2 text-sm">
          <input
            type="checkbox"
            className="size-4 rounded border-input"
            checked={submitToProvincial}
            onChange={(e) => onSubmitToProvincialChange(e.target.checked)}
          />
          {toUiLabel("Queue Punjab PRA eIMS submission")}
        </label>
      ) : null}
    </BillingStepCard>
  );
}