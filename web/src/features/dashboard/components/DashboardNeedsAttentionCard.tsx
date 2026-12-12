import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import type { ReportsNavigation } from "@/features/reports/reportsNavigation";
import type { BillingLedgerRow } from "@/features/reports/api";
import type { DashboardSummary } from "../api";
import type { WorkerHealth } from "../api";
import type { DashboardAttentionItem } from "../types/attention";
import { outboxBacklogDetail } from "../utils/outboxBacklogCopy";
import { BellRing } from "lucide-react";
import { DashboardSectionCard } from "./DashboardSectionCard";

type Props = {
  data: DashboardSummary;
  attentionItems: DashboardAttentionItem[];
  retryingId: string | null;
  workerHealth: WorkerHealth | null;
  reportRange: Omit<ReportsNavigation, "nonce" | "reportsTab">;
  onRetryFbr: (row: BillingLedgerRow) => void;
  onRetryPra: (row: BillingLedgerRow) => void;
  onOpenReports?: (nav: Omit<ReportsNavigation, "nonce">) => void;
};

export function DashboardNeedsAttentionCard({
  data,
  attentionItems,
  retryingId,
  workerHealth,
  reportRange,
  onRetryFbr,
  onRetryPra,
  onOpenReports,
}: Props) {
  const outboxDetail = outboxBacklogDetail(data.outboxPendingCount, workerHealth?.lastDispatchUtc);
  const hasDestructive = attentionItems.some((i) => i.variant === "destructive");
  const hasAnything = attentionItems.length > 0 || data.outboxPendingCount > 0 || data.fiscalPendingCount > 0;
  const accent = !hasAnything ? "success" : hasDestructive ? "danger" : "warning";

  return (
    <DashboardSectionCard
      title="Needs attention"
      description="Resolve these to keep compliance at 100%."
      icon={<BellRing className="h-4 w-4" />}
      accent={accent}
    >
        {attentionItems.length === 0 && data.outboxPendingCount === 0 && data.fiscalPendingCount === 0 ? (
          <p className="text-sm text-muted-foreground">Nothing flagged in this period.</p>
        ) : null}
        {attentionItems.map((item) => (
          <div
            key={`${item.kind}-${item.rowId}`}
            className="flex flex-wrap items-start justify-between gap-2 rounded-xl border bg-muted/15 px-3.5 py-3"
          >
            <div className="min-w-0 space-y-0.5">
              <p className="text-sm font-medium">{item.title}</p>
              <p className="text-xs text-muted-foreground">{item.detail}</p>
            </div>
            <div className="flex items-center gap-2">
              <Badge variant={item.variant}>{item.badge}</Badge>
              <Button
                type="button"
                size="sm"
                variant="outline"
                disabled={retryingId === item.rowId}
                onClick={() => void (item.kind === "fbr" ? onRetryFbr(item.row) : onRetryPra(item.row))}
              >
                {item.actionLabel}
              </Button>
            </div>
          </div>
        ))}
        {data.outboxPendingCount > 0 ? (
          <div className="flex flex-wrap items-start justify-between gap-2 rounded-xl border bg-muted/15 px-3.5 py-3">
            <div>
              <p className="text-sm font-medium">Outbox backlog</p>
              <p className="text-xs text-muted-foreground">{outboxDetail}</p>
            </div>
            <div className="flex items-center gap-2">
              <Badge variant="warning">Pending</Badge>
              {onOpenReports ? (
                <Button
                  type="button"
                  size="sm"
                  variant="outline"
                  onClick={() =>
                    onOpenReports({
                      ...reportRange,
                      ledgerFailureFilter: "action-needed",
                      reportsTab: "ledger",
                      scrollTo: "ledger",
                    })
                  }
                >
                  Review
                </Button>
              ) : null}
            </div>
          </div>
        ) : null}
        {data.fiscalPendingCount > 0 ? (
          <div className="flex flex-wrap items-start justify-between gap-2 rounded-xl border bg-muted/15 px-3.5 py-3">
            <div>
              <p className="text-sm font-medium">FBR pending</p>
              <p className="text-xs text-muted-foreground">{data.fiscalPendingCount} invoice(s) in queue</p>
            </div>
            <Badge variant="warning">Pending</Badge>
          </div>
        ) : null}
    </DashboardSectionCard>
  );
}