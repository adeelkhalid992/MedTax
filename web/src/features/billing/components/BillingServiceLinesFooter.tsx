import { toUiLabel } from "@/lib/text/uiLabelCase";
import type { ServiceLinesSummary } from "../utils/summarizeServiceLines";
import { formatBillingMoney } from "../utils/formatBillingMoney";

type BillingServiceLinesFooterProps = {
  summary: ServiceLinesSummary;
};

export function BillingServiceLinesFooter({ summary }: BillingServiceLinesFooterProps) {
  return (
    <footer
      className="sticky bottom-0 z-[1] flex flex-wrap items-center justify-between gap-x-4 gap-y-1 border-t border-border bg-muted/95 px-3 py-2.5 text-sm backdrop-blur-sm"
      aria-live="polite"
    >
      <span className="text-muted-foreground">
        {toUiLabel("Items")}:{" "}
        <span className="font-semibold tabular-nums text-foreground">{summary.itemCount}</span>
      </span>
      <span className="text-muted-foreground">
        {toUiLabel("Quantity")}:{" "}
        <span className="font-semibold tabular-nums text-foreground">{summary.totalQuantity}</span>
      </span>
      <span className="text-muted-foreground">
        {toUiLabel("Total amount")}:{" "}
        <span className="font-semibold tabular-nums text-foreground">
          {formatBillingMoney(summary.totalAmount)}
        </span>
      </span>
    </footer>
  );
}