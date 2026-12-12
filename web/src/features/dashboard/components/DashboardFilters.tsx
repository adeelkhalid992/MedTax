import { DateRangeFilterBar } from "@/components/DateRangeFilterBar";
import type { TenantOutlet } from "@/features/outlets/api";
import { SlidersHorizontal } from "lucide-react";
import { DashboardSectionCard } from "./DashboardSectionCard";

type Props = {
  dateFrom: string;
  dateTo: string;
  onDateFromChange: (v: string) => void;
  onDateToChange: (v: string) => void;
  outletId: string;
  onOutletChange: (v: string) => void;
  outlets: TenantOutlet[];
  onApply: () => void;
};

export function DashboardFilters(props: Props) {
  return (
    <DashboardSectionCard
      title="Filters"
      description="Limit metrics and invoices by date range and outlet."
      icon={<SlidersHorizontal className="h-4 w-4" />}
      accent="info"
      contentClassName="space-y-0"
    >
      <DateRangeFilterBar {...props} variant="unstyled" />
    </DashboardSectionCard>
  );
}