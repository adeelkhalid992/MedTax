import type { ReactNode } from "react";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { cn } from "@/lib/utils";

type Accent = "primary" | "info" | "success" | "warning" | "danger";

const ACCENT_STYLES: Record<
  Accent,
  {
    stripe: string;
    icon: string;
    headerBg: string;
  }
> = {
  primary: {
    stripe: "from-primary/70 via-primary/20 to-transparent",
    icon: "bg-primary/10 text-primary",
    headerBg: "bg-gradient-to-b from-primary/10 to-transparent dark:from-primary/15",
  },
  info: {
    stripe: "from-sky-500/70 via-sky-500/20 to-transparent",
    icon: "bg-sky-500/10 text-sky-700 dark:text-sky-300",
    headerBg: "bg-gradient-to-b from-sky-500/10 to-transparent dark:from-sky-500/15",
  },
  success: {
    stripe: "from-emerald-500/70 via-emerald-500/20 to-transparent",
    icon: "bg-emerald-500/10 text-emerald-700 dark:text-emerald-300",
    headerBg: "bg-gradient-to-b from-emerald-500/10 to-transparent dark:from-emerald-500/15",
  },
  warning: {
    stripe: "from-amber-500/70 via-amber-500/20 to-transparent",
    icon: "bg-amber-500/10 text-amber-800 dark:text-amber-300",
    headerBg: "bg-gradient-to-b from-amber-500/10 to-transparent dark:from-amber-500/15",
  },
  danger: {
    stripe: "from-destructive/70 via-destructive/20 to-transparent",
    icon: "bg-destructive/10 text-destructive",
    headerBg: "bg-gradient-to-b from-destructive/10 to-transparent dark:from-destructive/15",
  },
};

type Props = {
  title: string;
  description?: string;
  icon: ReactNode;
  accent?: Accent;
  action?: ReactNode;
  className?: string;
  contentClassName?: string;
  children: ReactNode;
};

export function DashboardSectionCard({
  title,
  description,
  icon,
  accent = "primary",
  action,
  className,
  contentClassName,
  children,
}: Props) {
  const styles = ACCENT_STYLES[accent];

  return (
    <Card className={cn("pt-0 shadow-sm ring-foreground/10", className)}>
      <div className={cn("h-1 w-full bg-gradient-to-r", styles.stripe)} />
      <CardHeader className={cn("border-b pb-3", styles.headerBg)}>
        <div className="flex items-start gap-3">
          <div className={cn("mt-0.5 flex h-9 w-9 shrink-0 items-center justify-center rounded-lg", styles.icon)}>
            {icon}
          </div>
          <div className="min-w-0 flex-1">
            <CardTitle className="text-base font-semibold tracking-tight">{title}</CardTitle>
            {description ? <CardDescription className="text-sm">{description}</CardDescription> : null}
          </div>
          {action ? <div className="shrink-0">{action}</div> : null}
        </div>
      </CardHeader>
      <CardContent className={cn("space-y-3", contentClassName)}>{children}</CardContent>
    </Card>
  );
}

