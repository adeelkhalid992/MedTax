import { useState, type ReactNode } from "react";
import { Menu } from "lucide-react";
import type { AppTab } from "@/components/layout/Sidebar";
import { Sidebar } from "@/components/layout/Sidebar";
import { ThemeToggle } from "@/components/ThemeToggle";
import { Button } from "@/components/ui/button";
import { Sheet, SheetContent } from "@/components/ui/sheet";
import { cn } from "@/lib/utils";

const TAB_TITLES: Record<AppTab, string> = {
  dashboard: "Operations",
  patients: "Patients",
  billing: "Billing",
  catalog: "Catalog",
  outlets: "Outlets",
  users: "Users",
  reports: "Reports",
  settings: "Settings",
  help: "Help",
};

type AppShellProps = {
  tab: AppTab;
  admin: boolean;
  onNavigate: (tab: AppTab) => void;
  onLogoutRequest: () => void;
  children: ReactNode;
};

export function AppShell({ tab, admin, onNavigate, onLogoutRequest, children }: AppShellProps) {
  const [mobileOpen, setMobileOpen] = useState(false);

  const mainWidthClass =
    tab === "dashboard" || tab === "billing"
      ? "max-w-screen-2xl"
      : "max-w-7xl";

  return (
    <div className="flex min-h-svh bg-background">
      <div className="hidden lg:flex">
        <Sidebar tab={tab} admin={admin} onNavigate={onNavigate} onLogoutRequest={onLogoutRequest} />
      </div>

      <Sheet open={mobileOpen} onOpenChange={setMobileOpen}>
        <SheetContent side="left" className="w-60 max-w-[85vw] p-0">
          <Sidebar
            tab={tab}
            admin={admin}
            onNavigate={onNavigate}
            onLogoutRequest={() => {
              setMobileOpen(false);
              onLogoutRequest();
            }}
            onNavigated={() => setMobileOpen(false)}
          />
        </SheetContent>
      </Sheet>

      <div className="flex min-w-0 flex-1 flex-col">
        <header className="flex items-center gap-3 border-b bg-card px-4 py-3 lg:hidden">
          <Button type="button" variant="outline" size="icon" onClick={() => setMobileOpen(true)}>
            <Menu className="h-5 w-5" />
            <span className="sr-only">Open menu</span>
          </Button>
          <div className="min-w-0 flex-1">
            <p className="truncate text-sm font-medium text-primary">MedTax</p>
            <p className="truncate text-xs text-muted-foreground">{TAB_TITLES[tab]}</p>
          </div>
          <ThemeToggle showLabel={false} className="shrink-0" />
        </header>

        <main className={cn("mx-auto w-full flex-1 px-4 py-6 lg:px-8", mainWidthClass)}>
          {tab !== "dashboard" && tab !== "billing" ? (
            <div className="mb-6 hidden lg:block">
              <h2 className="text-2xl font-semibold tracking-tight">{TAB_TITLES[tab]}</h2>
            </div>
          ) : null}
          {children}
        </main>
      </div>
    </div>
  );
}