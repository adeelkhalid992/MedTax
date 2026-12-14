import type { ReactNode } from "react";
import { Card, CardContent } from "@/components/ui/card";
import { toUiLabel } from "@/lib/text/uiLabelCase";
import { cn } from "@/lib/utils";

type BillingStepCardProps = {
  step: number;
  title: string;
  description: string;
  children: ReactNode;
  className?: string;
  contentClassName?: string;
};

export function BillingStepCard({
  step,
  title,
  description,
  children,
  className,
  contentClassName,
}: BillingStepCardProps) {
  return (
    <Card className={cn("shadow-sm", className)}>
      <CardContent className={cn("grid gap-5 pt-6", contentClassName)}>
        <header className="flex gap-4">
          <div
            className="flex h-9 w-9 shrink-0 items-center justify-center rounded-full bg-primary text-sm font-semibold text-primary-foreground"
            aria-hidden
          >
            {step}
          </div>
          <div className="min-w-0 space-y-1">
            <h3 className="text-base font-semibold tracking-tight">{toUiLabel(title)}</h3>
            <p className="text-sm text-muted-foreground">{description}</p>
          </div>
        </header>
        {children}
      </CardContent>
    </Card>
  );
}