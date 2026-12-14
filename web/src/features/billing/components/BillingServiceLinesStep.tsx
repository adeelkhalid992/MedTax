import { Button } from "@/components/ui/button";
import type { CatalogService } from "@/features/catalog/api";
import type { ServiceLineDraft } from "../types/serviceLineDraft";
import { BillingServiceLinesTable } from "./BillingServiceLinesTable";
import { BillingStepCard } from "./BillingStepCard";

type BillingServiceLinesStepProps = {
  lines: ServiceLineDraft[];
  catalog: CatalogService[];
  onUpdateLine: (index: number, patch: Partial<ServiceLineDraft>) => void;
  onApplyCatalog: (index: number, serviceId: string) => void;
  onAddLine: () => void;
  onRemoveLine: (index: number) => void;
};

export function BillingServiceLinesStep({
  lines,
  catalog,
  onUpdateLine,
  onApplyCatalog,
  onAddLine,
  onRemoveLine,
}: BillingServiceLinesStepProps) {
  return (
    <BillingStepCard
      step={2}
      title="Services"
      description="Order per line: catalog item, description, quantity, rate, amount."
    >
      <BillingServiceLinesTable
        lines={lines}
        catalog={catalog}
        onUpdateLine={onUpdateLine}
        onApplyCatalog={onApplyCatalog}
        onRemoveLine={onRemoveLine}
      />
      <Button type="button" variant="outline" size="sm" className="w-fit" onClick={onAddLine}>
        Add line
      </Button>
    </BillingStepCard>
  );
}