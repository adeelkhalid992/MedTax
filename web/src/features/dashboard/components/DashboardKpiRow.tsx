import { Card, CardContent } from "@/components/ui/card";
import { cn } from "@/lib/utils";

type StatCard = { label: string; value: string };

type Props = {
  cards: StatCard[];
};

const KPI_ACCENTS = [
  "bg-sky-500/10",
  "bg-emerald-500/10",
  "bg-amber-500/10",
  "bg-violet-500/10",
] as const;

export function DashboardKpiRow({ cards }: Props) {
  return (
    <div className="grid grid-cols-2 gap-3 lg:grid-cols-4">
      {cards.map((c, idx) => (
        <Card key={c.label} className="relative overflow-hidden border-border/80 shadow-sm">
          <div
            className={cn(
              "pointer-events-none absolute -right-10 -top-10 h-28 w-28 rounded-full",
              KPI_ACCENTS[idx % KPI_ACCENTS.length],
            )}
          />
          <CardContent className="px-4 py-4">
            <p className="text-xs font-medium text-muted-foreground">{c.label}</p>
            <p className="mt-1 text-2xl font-semibold tracking-tight">{c.value}</p>
          </CardContent>
        </Card>
      ))}
    </div>
  );
}