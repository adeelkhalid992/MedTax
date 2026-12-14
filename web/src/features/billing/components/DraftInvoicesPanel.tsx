import { useRef } from "react";
import { formatRelativeUpdatedUtc } from "../utils/formatRelativeUpdatedUtc";
import { Badge } from "@/components/ui/badge";
import { Skeleton } from "@/components/ui/skeleton";
import { useBillingDraftsPanel } from "../hooks/useBillingDraftsPanel";
import { formatBillingMoney } from "../utils/formatBillingMoney";

type DraftInvoicesPanelProps = {
  outletId: string;
  refreshToken?: number;
  onOpenDraft: (billingId: string) => void;
};

export function DraftInvoicesPanel({ outletId, refreshToken = 0, onOpenDraft }: DraftInvoicesPanelProps) {
  const panel = useBillingDraftsPanel(outletId, refreshToken);
  const listRef = useRef<HTMLUListElement>(null);

  function handleScroll() {
    const el = listRef.current;
    if (!el || !panel.hasMore || panel.loadingMore) return;
    if (el.scrollTop + el.clientHeight >= el.scrollHeight - 24) panel.loadMore();
  }

  return (
    <div className="space-y-3">
      {panel.loading && panel.items.length === 0 ? (
        <div className="space-y-2">
          <Skeleton className="h-10 w-full" />
          <Skeleton className="h-10 w-full" />
        </div>
      ) : null}
      {panel.error ? <p className="text-sm text-destructive">{panel.error}</p> : null}
      {!panel.loading && panel.items.length === 0 && !panel.error ? (
        <p className="text-sm text-muted-foreground">No draft invoices.</p>
      ) : null}
      {panel.items.length > 0 ? (
        <ul
          ref={listRef}
          onScroll={handleScroll}
          className="max-h-64 divide-y overflow-y-auto rounded-lg border"
        >
          {panel.items.map((row) => (
            <li key={row.id}>
              <button
                type="button"
                className="flex w-full flex-col items-start gap-0.5 px-3 py-2.5 text-left text-sm hover:bg-muted/50"
                onClick={() => onOpenDraft(row.id)}
              >
                <span className="flex flex-wrap items-center gap-1.5">
                  <span className="font-mono text-xs">{row.invoiceNumber}</span>
                  <Badge variant="secondary">Draft</Badge>
                  <span>{row.patientName}</span>
                  <span className="tabular-nums text-muted-foreground">{formatBillingMoney(row.grandTotal)}</span>
                </span>
                <span className="text-xs text-muted-foreground">
                  Updated {formatRelativeUpdatedUtc(row.updatedAtUtc)}
                </span>
              </button>
            </li>
          ))}
          {panel.loadingMore ? (
            <li className="px-3 py-2 text-xs text-muted-foreground">Loading more…</li>
          ) : null}
        </ul>
      ) : null}
    </div>
  );
}