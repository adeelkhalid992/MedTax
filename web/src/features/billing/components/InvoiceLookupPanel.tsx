import { useRef } from "react";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Skeleton } from "@/components/ui/skeleton";
import { Badge } from "@/components/ui/badge";
import { FBR_STATUS_SHORT } from "../constants/fiscalStatusLabels";
import { INVOICE_LIFECYCLE_DRAFT } from "../constants/invoiceLifecycle";
import { useInvoiceLookupSearch } from "../hooks/useInvoiceLookupSearch";
import { formatBillingMoney } from "../utils/formatBillingMoney";

type InvoiceLookupPanelProps = {
  onOpenInvoice: (billingId: string) => void;
};

export function InvoiceLookupPanel({ onOpenInvoice }: InvoiceLookupPanelProps) {
  const search = useInvoiceLookupSearch();
  const listRef = useRef<HTMLUListElement>(null);

  function handleScroll() {
    const el = listRef.current;
    if (!el || !search.hasMore || search.loadingMore) return;
    const nearBottom = el.scrollTop + el.clientHeight >= el.scrollHeight - 24;
    if (nearBottom) search.loadMore();
  }

  const showHint = search.query.trim().length > 0 && search.query.trim().length < search.minQueryLength;
  const showEmpty =
    !search.loading &&
    search.query.trim().length >= search.minQueryLength &&
    search.items.length === 0 &&
    !search.error;

  return (
    <div className="space-y-3">
      <Label htmlFor="invoice-lookup-search">Invoice number</Label>
      <Input
        id="invoice-lookup-search"
        type="search"
        value={search.query}
        onChange={(e) => search.setQuery(e.target.value)}
        placeholder="Type invoice #, patient name, or MR#"
        autoComplete="off"
      />

      {showHint ? (
        <p className="text-xs text-muted-foreground">
          Type at least {search.minQueryLength} characters to search.
        </p>
      ) : null}

      {search.loading && search.items.length === 0 ? (
        <div className="space-y-2">
          <Skeleton className="h-10 w-full" />
          <Skeleton className="h-10 w-full" />
        </div>
      ) : null}

      {search.error ? <p className="text-sm text-destructive">{search.error}</p> : null}

      {showEmpty ? (
        <p className="text-sm text-muted-foreground">No invoices match your search.</p>
      ) : null}

      {search.totalCount > 0 ? (
        <p className="text-xs text-muted-foreground">
          Showing 1–{search.items.length} of {search.totalCount} matches
          {search.hasMore ? " — scroll for more" : ""}
        </p>
      ) : null}

      {search.items.length > 0 ? (
        <ul
          ref={listRef}
          onScroll={handleScroll}
          className="max-h-64 divide-y overflow-y-auto rounded-lg border"
        >
          {search.items.map((row) => (
            <li key={row.id}>
              <button
                type="button"
                className="flex w-full flex-col items-start gap-0.5 px-3 py-2.5 text-left text-sm hover:bg-muted/50"
                onClick={() => onOpenInvoice(row.id)}
              >
                <span className="flex flex-wrap items-center gap-1">
                  <span className="font-mono text-xs">{row.invoiceNumber}</span>
                  {row.lifecycleStatus === INVOICE_LIFECYCLE_DRAFT ? (
                    <Badge variant="secondary">Draft</Badge>
                  ) : null}
                  <span className="text-muted-foreground"> · </span>
                  <span>{row.patientName}</span>
                  <span className="text-muted-foreground"> · </span>
                  <span className="tabular-nums">{formatBillingMoney(row.grandTotal)}</span>
                  {row.lifecycleStatus !== INVOICE_LIFECYCLE_DRAFT ? (
                    <>
                      <span className="text-muted-foreground"> · </span>
                      <span>{FBR_STATUS_SHORT[row.fiscalStatus] ?? row.fiscalStatus}</span>
                    </>
                  ) : null}
                </span>
                <span className="text-xs text-muted-foreground">
                  {row.invoiceDate ?? "No date"} · {row.outletName}
                </span>
              </button>
            </li>
          ))}
          {search.loadingMore ? (
            <li className="px-3 py-2 text-xs text-muted-foreground">Loading more…</li>
          ) : null}
        </ul>
      ) : null}
    </div>
  );
}