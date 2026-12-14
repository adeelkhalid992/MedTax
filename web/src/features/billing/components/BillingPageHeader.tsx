import type { RefObject } from "react";
import { Plus } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Label } from "@/components/ui/label";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import type { TenantOutlet } from "@/features/outlets/api";
import { selectItemLabel } from "@/lib/selectItemLabel";
import { toUiLabel } from "@/lib/text/uiLabelCase";

type BillingPageHeaderProps = {
  outlets: TenantOutlet[];
  outletId: string;
  onOutletChange: (outletId: string) => void;
  onRegisterPatient: () => void;
  registerButtonRef?: RefObject<HTMLButtonElement | null>;
};

export function BillingPageHeader({
  outlets,
  outletId,
  onOutletChange,
  onRegisterPatient,
  registerButtonRef,
}: BillingPageHeaderProps) {
  return (
    <div className="flex flex-col gap-4 lg:flex-row lg:items-start lg:justify-between">
      <div className="min-w-0 space-y-1">
        <h2 className="text-2xl font-semibold tracking-tight text-foreground">{toUiLabel("New invoice")}</h2>
        <p className="text-sm text-muted-foreground">
          Complete the steps in order. Totals stay in view while you work.
        </p>
      </div>
      <div className="flex flex-wrap items-end gap-3">
        {outlets.length > 0 ? (
          <div className="grid min-w-[180px] gap-1.5">
            <Label htmlFor="billing-outlet" className="text-xs text-muted-foreground">
              Outlet
            </Label>
            <Select
              value={outletId}
              onValueChange={(v) => {
                if (v) onOutletChange(v);
              }}
            >
              <SelectTrigger id="billing-outlet" className="bg-background">
                <SelectValue placeholder="Select outlet">
                  {(value) => selectItemLabel(outlets, value, "Select outlet")}
                </SelectValue>
              </SelectTrigger>
              <SelectContent>
                {outlets.map((o) => (
                  <SelectItem key={o.id} value={o.id}>
                    {o.name}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>
        ) : null}
        <Button
          ref={registerButtonRef}
          type="button"
          className="h-9"
          onClick={onRegisterPatient}
        >
          <Plus className="size-4 shrink-0" aria-hidden />
          Register patient
        </Button>
      </div>
    </div>
  );
}