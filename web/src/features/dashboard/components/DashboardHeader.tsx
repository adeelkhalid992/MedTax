import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Building2 } from "lucide-react";

type Props = {
  asOfDate: string;
  periodLabel: string;
  onNavigatePatients?: () => void;
  onNavigateBilling?: () => void;
};

export function DashboardHeader({
  asOfDate,
  periodLabel,
  onNavigatePatients,
  onNavigateBilling,
}: Props) {
  return (
    <div className="flex flex-col gap-4 lg:flex-row lg:items-start lg:justify-between">
      <div className="space-y-1">
        <div className="flex flex-wrap items-center gap-2">
          <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-primary/10 text-primary">
            <Building2 className="h-4 w-4" />
          </div>
          <h2 className="text-2xl font-semibold tracking-tight">Operations</h2>
          <Badge variant="secondary" className="rounded-full">
            Period {periodLabel}
          </Badge>
        </div>
        <p className="text-sm text-muted-foreground">As of {asOfDate} (UTC)</p>
      </div>
      <div className="flex flex-wrap gap-2">
        {onNavigatePatients ? (
          <Button type="button" variant="outline" onClick={onNavigatePatients}>
            Find patient
          </Button>
        ) : null}
        {onNavigateBilling ? (
          <Button type="button" onClick={onNavigateBilling}>
            New invoice
          </Button>
        ) : null}
      </div>
    </div>
  );
}