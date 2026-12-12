import type { ReactNode } from "react";
import {
  Building2,
  FileText,
  HelpCircle,
  LayoutDashboard,
  LogOut,
  Package,
  Receipt,
  Settings,
  UserCog,
  Users,
} from "lucide-react";
import { NavItem } from "@/components/layout/NavItem";
import { ThemeToggle } from "@/components/ThemeToggle";
import { Separator } from "@/components/ui/separator";
import { Button } from "@/components/ui/button";

export type AppTab =
  | "dashboard"
  | "patients"
  | "billing"
  | "catalog"
  | "outlets"
  | "users"
  | "reports"
  | "settings"
  | "help";

type SidebarProps = {
  tab: AppTab;
  admin: boolean;
  onNavigate: (tab: AppTab) => void;
  onLogoutRequest: () => void;
  onNavigated?: () => void;
};

function NavGroup({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="space-y-1">
      <p className="px-2 text-xs font-medium tracking-wide text-muted-foreground uppercase">{label}</p>
      <div className="space-y-0.5">{children}</div>
    </div>
  );
}

export function Sidebar({ tab, admin, onNavigate, onLogoutRequest, onNavigated }: SidebarProps) {
  function go(next: AppTab) {
    onNavigate(next);
    onNavigated?.();
  }

  return (
    <aside className="flex h-full w-60 flex-col border-r bg-card">
      <div className="border-b px-4 py-4">
        <h1 className="text-xl font-semibold text-primary">MedTax</h1>
        <p className="text-xs text-muted-foreground">Medical Tax &amp; Billing</p>
      </div>

      <nav className="flex-1 space-y-4 overflow-y-auto p-2">
        <NavGroup label="Operations">
          <NavItem
            icon={LayoutDashboard}
            label="Dashboard"
            active={tab === "dashboard"}
            onClick={() => go("dashboard")}
          />
          <NavItem icon={Receipt} label="Billing" active={tab === "billing"} onClick={() => go("billing")} />
          <NavItem icon={Users} label="Patients" active={tab === "patients"} onClick={() => go("patients")} />
          <NavItem icon={FileText} label="Reports" active={tab === "reports"} onClick={() => go("reports")} />
        </NavGroup>

        {admin ? (
          <NavGroup label="Admin">
            <NavItem icon={Package} label="Catalog" active={tab === "catalog"} onClick={() => go("catalog")} />
            <NavItem icon={Building2} label="Outlets" active={tab === "outlets"} onClick={() => go("outlets")} />
            <NavItem icon={UserCog} label="Users" active={tab === "users"} onClick={() => go("users")} />
          </NavGroup>
        ) : null}

        <NavGroup label="System">
          <NavItem icon={Settings} label="Settings" active={tab === "settings"} onClick={() => go("settings")} />
          <NavItem icon={HelpCircle} label="Help" active={tab === "help"} onClick={() => go("help")} />
        </NavGroup>
      </nav>

      <div className="space-y-1 border-t p-2">
        <ThemeToggle className="w-full" />
        <Separator className="my-1" />
        <Button
          type="button"
          variant="ghost"
          className="w-full justify-start text-destructive hover:text-destructive"
          onClick={onLogoutRequest}
        >
          <LogOut className="mr-2 h-4 w-4" />
          Log Out
        </Button>
      </div>
    </aside>
  );
}