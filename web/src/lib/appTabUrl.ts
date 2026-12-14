import type { AppTab } from "@/components/layout/Sidebar";

const ALL_TABS: AppTab[] = [
  "dashboard",
  "patients",
  "billing",
  "catalog",
  "outlets",
  "users",
  "reports",
  "settings",
  "help",
];

const ADMIN_ONLY_TABS = new Set<AppTab>(["catalog", "outlets", "users"]);

function isAppTab(value: string): value is AppTab {
  return (ALL_TABS as string[]).includes(value);
}

export function parseAppTabFromHash(): AppTab | null {
  const segment = window.location.hash.replace(/^#\/?/, "").split(/[/?]/)[0]?.trim();
  if (!segment || !isAppTab(segment)) return null;
  return segment;
}

export function sanitizeAppTab(tab: AppTab, admin: boolean): AppTab {
  if (!admin && ADMIN_ONLY_TABS.has(tab)) return "dashboard";
  return tab;
}

export function initialAppTab(admin: boolean): AppTab {
  const fromHash = parseAppTabFromHash();
  if (fromHash) return sanitizeAppTab(fromHash, admin);
  return "dashboard";
}

export function writeAppTabHash(tab: AppTab) {
  const url = new URL(window.location.href);
  url.hash = tab === "dashboard" ? "" : tab;
  const next = url.toString();
  if (next !== window.location.href) {
    window.history.replaceState(null, "", next);
  }
}