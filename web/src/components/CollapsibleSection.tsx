import { ChevronDown } from "lucide-react";
import { useId, useState, type ReactNode } from "react";
import { toUiLabel } from "@/lib/text/uiLabelCase";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";

type CollapsibleSectionProps = {
  title: string;
  description?: string;
  defaultOpen?: boolean;
  open?: boolean;
  onOpenChange?: (open: boolean) => void;
  children: ReactNode;
  className?: string;
};

export function CollapsibleSection({
  title,
  description,
  defaultOpen = false,
  open: controlledOpen,
  onOpenChange,
  children,
  className,
}: CollapsibleSectionProps) {
  const [internalOpen, setInternalOpen] = useState(defaultOpen);
  const open = controlledOpen ?? internalOpen;
  const setOpen = (next: boolean) => {
    if (controlledOpen === undefined) setInternalOpen(next);
    onOpenChange?.(next);
  };
  const panelId = useId();

  return (
    <section className={cn("rounded-xl border bg-card", className)}>
      <Button
        type="button"
        variant="ghost"
        className="flex h-auto w-full items-center justify-between gap-2 rounded-xl px-4 py-3 font-medium hover:bg-muted/50"
        aria-expanded={open}
        aria-controls={panelId}
        onClick={() => setOpen(!open)}
      >
        <span className="text-left">
          <span className="block text-sm">{toUiLabel(title)}</span>
          {description ? <span className="block text-xs font-normal text-muted-foreground">{description}</span> : null}
        </span>
        <ChevronDown className={cn("h-4 w-4 shrink-0 transition-transform", open && "rotate-180")} />
      </Button>
      {open ? (
        <div id={panelId} className="border-t px-4 py-4">
          {children}
        </div>
      ) : null}
    </section>
  );
}