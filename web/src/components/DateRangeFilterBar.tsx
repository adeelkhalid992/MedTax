import type { ReactNode } from "react";
import { Card } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { cn } from "@/lib/utils";

type OutletOption = { id: string; name: string };

type DateRangeFilterBarProps = {
  dateFrom: string;
  dateTo: string;
  onDateFromChange: (v: string) => void;
  onDateToChange: (v: string) => void;
  outletId: string;
  onOutletChange: (v: string) => void;
  outlets: OutletOption[];
  onApply: () => void;
  onReset?: () => void;
  extra?: ReactNode;
  variant?: "card" | "unstyled";
  className?: string;
};

const ALL_OUTLETS_VALUE = "__all__";

function FilterField({ label, htmlFor, children }: { label: string; htmlFor: string; children: ReactNode }) {
  return (
    <div className="flex w-44 flex-col gap-1.5">
      <Label htmlFor={htmlFor} className="min-h-5 shrink-0">
        {label}
      </Label>
      <div className="flex h-9 w-full items-stretch">{children}</div>
    </div>
  );
}

export function DateRangeFilterBar({
  dateFrom,
  dateTo,
  onDateFromChange,
  onDateToChange,
  outletId,
  onOutletChange,
  outlets,
  onApply,
  onReset,
  extra,
  variant = "card",
  className,
}: DateRangeFilterBarProps) {
  const content = (
    <div className={cn("flex flex-wrap items-end gap-3", className)}>
      <FilterField label="From" htmlFor="filter-from">
        <Input
          id="filter-from"
          type="date"
          className="h-full min-h-0"
          value={dateFrom}
          onChange={(e) => onDateFromChange(e.target.value)}
        />
      </FilterField>
      <FilterField label="To" htmlFor="filter-to">
        <Input
          id="filter-to"
          type="date"
          className="h-full min-h-0"
          value={dateTo}
          onChange={(e) => onDateToChange(e.target.value)}
        />
      </FilterField>
      <FilterField label="Outlet" htmlFor="filter-outlet">
        <Select
          value={outletId || ALL_OUTLETS_VALUE}
          onValueChange={(v) => onOutletChange(!v || v === ALL_OUTLETS_VALUE ? "" : v)}
        >
          <SelectTrigger id="filter-outlet" className="h-full min-h-0">
            <SelectValue placeholder="All outlets">
              {(value) => {
                if (!value || value === ALL_OUTLETS_VALUE) return "All outlets";
                return outlets.find((o) => o.id === value)?.name ?? "All outlets";
              }}
            </SelectValue>
          </SelectTrigger>
          <SelectContent>
            <SelectItem value={ALL_OUTLETS_VALUE}>All outlets</SelectItem>
            {outlets.map((o) => (
              <SelectItem key={o.id} value={o.id}>
                {o.name}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      </FilterField>
      {extra}
      <div className="flex h-9 items-center gap-2">
        <Button type="button" onClick={onApply}>
          Apply
        </Button>
        {onReset ? (
          <Button type="button" variant="outline" onClick={onReset}>
            Reset Filters
          </Button>
        ) : null}
      </div>
    </div>
  );

  return (
    variant === "unstyled" ? (
      content
    ) : (
      <Card className="overflow-visible p-4">{content}</Card>
    )
  );
}