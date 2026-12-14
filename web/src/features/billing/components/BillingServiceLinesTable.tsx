import { useMemo } from "react";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";
import { Input } from "@/components/ui/input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import {
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import type { CatalogService } from "@/features/catalog/api";
import { selectItemLabel } from "@/lib/selectItemLabel";
import { lineAmount } from "../lib/billingCalculations";
import type { ServiceLineDraft } from "../types/serviceLineDraft";
import { formatBillingMoney } from "../utils/formatBillingMoney";
import { summarizeValidServiceLines } from "../utils/summarizeServiceLines";
import { BillingServiceLinesFooter } from "./BillingServiceLinesFooter";

type BillingServiceLinesTableProps = {
  lines: ServiceLineDraft[];
  catalog: CatalogService[];
  onUpdateLine: (index: number, patch: Partial<ServiceLineDraft>) => void;
  onApplyCatalog: (index: number, serviceId: string) => void;
  onRemoveLine: (index: number) => void;
};

export function BillingServiceLinesTable({
  lines,
  catalog,
  onUpdateLine,
  onApplyCatalog,
  onRemoveLine,
}: BillingServiceLinesTableProps) {
  const showCatalog = catalog.length > 0;
  const summary = useMemo(() => summarizeValidServiceLines(lines), [lines]);
  const showFooter = summary.itemCount > 0;

  return (
    <div
      data-slot="billing-lines-grid"
      className={cn(
        "flex w-full flex-col overflow-hidden rounded-lg border border-border bg-card shadow-sm",
        showFooter ? "max-h-[calc(2.5rem+2.75rem*5+2.75rem)]" : "max-h-[calc(2.5rem+2.75rem*5)]",
      )}
    >
      <div className="min-h-0 flex-1 overflow-auto">
      <table className="w-full caption-bottom text-sm">
        <TableHeader className="sticky top-0 z-[1] bg-muted/95 backdrop-blur-sm shadow-[0_1px_0_0_hsl(var(--border))]">
          <TableRow className="border-b border-border bg-muted/40 hover:bg-muted/40">
            {showCatalog ? <TableHead className="min-w-[160px]">Catalog item</TableHead> : null}
            <TableHead className="min-w-[140px]">Description</TableHead>
            <TableHead className="w-[72px]">Qty</TableHead>
            <TableHead className="w-[100px]">Rate (Rs)</TableHead>
            <TableHead className="w-[120px] text-right">Amount</TableHead>
            <TableHead className="w-[88px]" />
          </TableRow>
        </TableHeader>
        <TableBody>
          {lines.map((line, index) => {
            const rate = Number.parseFloat(line.rate) || 0;
            const amount = lineAmount(rate, line.quantity);
            return (
              <TableRow key={index}>
                {showCatalog ? (
                  <TableCell className="align-middle">
                    <Select
                      value={line.catalogServiceId || undefined}
                      onValueChange={(v) => {
                        if (typeof v === "string") onApplyCatalog(index, v);
                      }}
                    >
                      <SelectTrigger className="h-9">
                        <SelectValue placeholder="Pick from catalog">
                          {(value) => selectItemLabel(catalog, value, "Pick from catalog")}
                        </SelectValue>
                      </SelectTrigger>
                      <SelectContent>
                        {catalog.map((s) => (
                          <SelectItem key={s.id} value={s.id}>
                            {s.name}
                          </SelectItem>
                        ))}
                      </SelectContent>
                    </Select>
                  </TableCell>
                ) : null}
                <TableCell className="align-middle">
                  <Input
                    className="h-9"
                    placeholder="Description"
                    value={line.description}
                    onChange={(e) =>
                      onUpdateLine(index, {
                        description: e.target.value,
                        catalogServiceId: "",
                      })
                    }
                    required
                  />
                </TableCell>
                <TableCell className="align-middle">
                  <Input
                    className="h-9"
                    type="number"
                    min={1}
                    value={line.quantity}
                    onChange={(e) => onUpdateLine(index, { quantity: Number(e.target.value) || 1 })}
                  />
                </TableCell>
                <TableCell className="align-middle">
                  <Input
                    className="h-9"
                    type="number"
                    min={0}
                    step="0.01"
                    value={line.rate}
                    onChange={(e) => onUpdateLine(index, { rate: e.target.value })}
                  />
                </TableCell>
                <TableCell className="align-middle text-right text-sm tabular-nums">
                  {formatBillingMoney(amount)}
                </TableCell>
                <TableCell className="align-middle text-right">
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    className="h-8"
                    onClick={() => onRemoveLine(index)}
                    disabled={lines.length <= 1}
                  >
                    Remove
                  </Button>
                </TableCell>
              </TableRow>
            );
          })}
        </TableBody>
      </table>
      </div>
      {showFooter ? <BillingServiceLinesFooter summary={summary} /> : null}
    </div>
  );
}