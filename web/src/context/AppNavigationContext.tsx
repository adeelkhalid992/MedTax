import { createContext, useContext, useMemo, type ReactNode } from "react";
import type { AppTab } from "@/components/layout/Sidebar";
import type { Patient } from "@/features/patients/api";
import type { ReportsNavigation } from "@/features/reports/reportsNavigation";

export type AppNavigationValue = {
  goToTab: (tab: AppTab) => void;
  billPatient: (patient: Patient) => void;
  openReports: (nav: Omit<ReportsNavigation, "nonce">) => void;
};

const AppNavigationContext = createContext<AppNavigationValue | null>(null);

type ProviderProps = {
  value: AppNavigationValue;
  children: ReactNode;
};

export function AppNavigationProvider({ value, children }: ProviderProps) {
  const memo = useMemo(() => value, [value]);
  return <AppNavigationContext.Provider value={memo}>{children}</AppNavigationContext.Provider>;
}

export function useAppNavigation(): AppNavigationValue {
  const ctx = useContext(AppNavigationContext);
  if (!ctx) {
    throw new Error("useAppNavigation must be used within AppNavigationProvider");
  }
  return ctx;
}

export function useAppNavigationOptional(): AppNavigationValue | null {
  return useContext(AppNavigationContext);
}