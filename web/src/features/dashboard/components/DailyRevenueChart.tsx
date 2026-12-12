import { cn } from "@/lib/utils";
import type { DailyRevenuePoint } from "../dashboardLedger";
import { formatMoney } from "../utils/formatMoney";

type Props = {
  points: DailyRevenuePoint[];
  maxDaily: number;
};

export function DailyRevenueChart({ points, maxDaily }: Props) {
  return (
    <div className="rounded-2xl border bg-gradient-to-b from-muted/20 to-transparent p-4">
      <p className="text-sm font-medium">Daily revenue</p>
      <p className="text-xs text-muted-foreground">Rs in thousands · latest day highlighted</p>
      <div className="mt-4 flex h-36 items-end justify-between gap-1">
        {points.map((point, index) => {
          const barPct = point.total <= 0 ? 4 : Math.max(12, Math.round((point.total / maxDaily) * 100));
          const isLatest = index === points.length - 1;
          return (
            <div key={point.date || index} className="flex h-full flex-1 flex-col items-center justify-end gap-1">
              <div
                title={point.date ? `${point.date}: ${formatMoney(point.total)}` : undefined}
                className={cn(
                  "w-full max-w-8 rounded-md transition-colors",
                  isLatest ? "bg-primary" : "bg-primary/25",
                )}
                style={{ height: `${barPct}%` }}
              />
              <span className="text-[10px] text-muted-foreground">{point.label}</span>
            </div>
          );
        })}
      </div>
    </div>
  );
}