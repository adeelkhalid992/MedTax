import type { LucideIcon } from "lucide-react";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";

type NavItemProps = {
  icon: LucideIcon;
  label: string;
  active: boolean;
  onClick: () => void;
};

export function NavItem({ icon: Icon, label, active, onClick }: NavItemProps) {
  return (
    <Button
      type="button"
      variant={active ? "secondary" : "ghost"}
      className={cn(
        "w-full justify-start gap-2 font-normal",
        active && "border-l-2 border-primary bg-primary/10 pl-[calc(0.5rem-2px)]",
      )}
      aria-current={active ? "page" : undefined}
      onClick={onClick}
    >
      <Icon className="h-4 w-4 shrink-0" />
      {label}
    </Button>
  );
}