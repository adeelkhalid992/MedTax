import { useCallback, useMemo, useState } from "react";
import { AppNavigationProvider } from "@/context/AppNavigationContext";
import { AppShell } from "@/components/layout/AppShell";
import type { AppTab } from "@/components/layout/Sidebar";
import { ConfirmDialog } from "@/components/ConfirmDialog";
import { useKeyboardShortcuts } from "@/hooks/useKeyboardShortcuts";
import { LoginForm } from "./features/auth/components/LoginForm";
import { BillingEntryForm } from "./features/billing/components/BillingEntryForm";
import { CatalogAdminPage } from "./features/catalog/components/CatalogAdminPage";
import { DashboardPage } from "./features/dashboard/components/DashboardPage";
import { HelpPage } from "./features/help/components/HelpPage";
import { OutletsAdminPage } from "./features/outlets/components/OutletsAdminPage";
import type { Patient } from "./features/patients/api";
import { PatientsPage } from "./features/patients/components/PatientsPage";
import { ReportsPage } from "./features/reports/components/ReportsPage";
import type { ReportsNavigation } from "./features/reports/reportsNavigation";
import { SettingsPage } from "./features/settings/components/SettingsPage";
import { UsersAdminPage } from "./features/users/components/UsersAdminPage";
import { useAuthSession } from "@/hooks/useAuthSession";
import { isTenantAdmin } from "./lib/api";

export default function App() {
  const { isAuthenticated: authed, markLoggedIn, signOut } = useAuthSession();
  const [tab, setTab] = useState<AppTab>("dashboard");
  const [billingPrefill, setBillingPrefill] = useState<{ patient: Patient; nonce: number } | null>(null);
  const [reportsNavigation, setReportsNavigation] = useState<ReportsNavigation | null>(null);
  const [settingsFocus, setSettingsFocus] = useState<"fbr" | null>(null);
  const [logoutConfirm, setLogoutConfirm] = useState(false);
  const [billingPrintNonce, setBillingPrintNonce] = useState(0);
  const admin = isTenantAdmin();

  const openReports = useCallback((nav: Omit<ReportsNavigation, "nonce">) => {
    setReportsNavigation({ ...nav, nonce: Date.now() });
    setTab("reports");
  }, []);

  function openSettings(focus?: "fbr") {
    setSettingsFocus(focus ?? null);
    setTab("settings");
  }

  const billPatient = useCallback((patient: Patient) => {
    setBillingPrefill({ patient, nonce: Date.now() });
    setTab("billing");
  }, []);

  function confirmLogout() {
    signOut();
    setTab("dashboard");
    setLogoutConfirm(false);
  }

  const navigationValue = useMemo(
    () => ({
      goToTab: setTab,
      billPatient,
      openReports,
    }),
    [billPatient, openReports],
  );

  useKeyboardShortcuts({
    onNewInvoice: authed ? () => setTab("billing") : undefined,
    onPrintReceipt:
      authed && tab === "billing"
        ? () => setBillingPrintNonce((n) => n + 1)
        : undefined,
  });

  if (!authed) {
    return <LoginForm onLoggedIn={markLoggedIn} />;
  }

  return (
    <AppNavigationProvider value={navigationValue}>
      <AppShell tab={tab} admin={admin} onNavigate={setTab} onLogoutRequest={() => setLogoutConfirm(true)}>
        {tab === "dashboard" && (
          <DashboardPage
            onOpenReports={openReports}
            onOpenSettings={openSettings}
            onNavigateBilling={() => setTab("billing")}
            onNavigatePatients={() => setTab("patients")}
          />
        )}
        {tab === "patients" && <PatientsPage onBillPatient={billPatient} />}
        {tab === "billing" && (
          <BillingEntryForm
            prefill={billingPrefill}
            onPrefillConsumed={() => setBillingPrefill(null)}
            onBillPatient={billPatient}
            printRequestNonce={billingPrintNonce}
          />
        )}
        {admin && tab === "catalog" && <CatalogAdminPage />}
        {admin && tab === "outlets" && <OutletsAdminPage />}
        {admin && tab === "users" && <UsersAdminPage />}
        {tab === "reports" && (
          <ReportsPage
            navigation={reportsNavigation}
            onNavigationConsumed={() => setReportsNavigation(null)}
            onBillPatient={billPatient}
          />
        )}
        {tab === "settings" && (
          <SettingsPage focus={settingsFocus} onFocusConsumed={() => setSettingsFocus(null)} />
        )}
        {tab === "help" && <HelpPage />}
      </AppShell>

      <ConfirmDialog
        open={logoutConfirm}
        onOpenChange={setLogoutConfirm}
        title="Log Out"
        description="Are you sure you want to log out of MedTax?"
        confirmLabel="Log Out"
        onConfirm={confirmLogout}
      />
    </AppNavigationProvider>
  );
}