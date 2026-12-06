import { useState } from "react";
import { getAuthToken, isTenantAdmin, logout } from "./lib/api";
import { LoginForm } from "./features/auth/components/LoginForm";
import { PatientsPage } from "./features/patients/components/PatientsPage";
import type { Patient } from "./features/patients/api";
import { BillingEntryForm } from "./features/billing/components/BillingEntryForm";
import { ReportsPage } from "./features/reports/components/ReportsPage";
import type { ReportsNavigation } from "./features/reports/reportsNavigation";
import { DashboardPage } from "./features/dashboard/components/DashboardPage";
import { SettingsPage } from "./features/settings/components/SettingsPage";
import { CatalogAdminPage } from "./features/catalog/components/CatalogAdminPage";
import { UsersAdminPage } from "./features/users/components/UsersAdminPage";
import { OutletsAdminPage } from "./features/outlets/components/OutletsAdminPage";
import { HelpPage } from "./features/help/components/HelpPage";

type Tab = "dashboard" | "patients" | "billing" | "catalog" | "outlets" | "users" | "reports" | "settings" | "help";

export default function App() {
  const [authed, setAuthed] = useState(() => !!getAuthToken());
  const [tab, setTab] = useState<Tab>("dashboard");
  const [billingPrefill, setBillingPrefill] = useState<{ patient: Patient; nonce: number } | null>(null);
  const [reportsNavigation, setReportsNavigation] = useState<ReportsNavigation | null>(null);
  const [settingsFocus, setSettingsFocus] = useState<"fbr" | null>(null);
  const admin = isTenantAdmin();

  function openReports(nav: Omit<ReportsNavigation, "nonce">) {
    setReportsNavigation({ ...nav, nonce: Date.now() });
    setTab("reports");
  }

  function openSettings(focus?: "fbr") {
    setSettingsFocus(focus ?? null);
    setTab("settings");
  }

  function billPatient(patient: Patient) {
    setBillingPrefill({ patient, nonce: Date.now() });
    setTab("billing");
  }

  if (!authed) {
    return (
      <main style={{ padding: 24, fontFamily: "system-ui" }}>
        <h1>MedTax</h1>
        <LoginForm onLoggedIn={() => setAuthed(true)} />
      </main>
    );
  }

  return (
    <main style={{ padding: 24, fontFamily: "system-ui", maxWidth: 1280 }}>
      <header style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
        <h1>MedTax</h1>
        <nav style={{ display: "flex", gap: 8, alignItems: "center" }}>
          <button type="button" onClick={() => setTab("dashboard")} disabled={tab === "dashboard"}>
            Dashboard
          </button>
          <button type="button" onClick={() => setTab("patients")} disabled={tab === "patients"}>
            Patients
          </button>
          <button type="button" onClick={() => setTab("billing")} disabled={tab === "billing"}>
            Billing
          </button>
          {admin && (
            <button type="button" onClick={() => setTab("catalog")} disabled={tab === "catalog"}>
              Catalog
            </button>
          )}
          {admin && (
            <button type="button" onClick={() => setTab("outlets")} disabled={tab === "outlets"}>
              Outlets
            </button>
          )}
          {admin && (
            <button type="button" onClick={() => setTab("users")} disabled={tab === "users"}>
              Users
            </button>
          )}
          <button type="button" onClick={() => setTab("reports")} disabled={tab === "reports"}>
            Reports
          </button>
          <button type="button" onClick={() => setTab("settings")} disabled={tab === "settings"}>
            Settings
          </button>
          <button type="button" onClick={() => setTab("help")} disabled={tab === "help"}>
            Help
          </button>
          <button
            type="button"
            onClick={() => {
              logout();
              setAuthed(false);
              setTab("dashboard");
            }}
          >
            Log out
          </button>
        </nav>
      </header>
      {tab === "dashboard" && <DashboardPage onOpenReports={openReports} onOpenSettings={openSettings} />}
      {tab === "patients" && <PatientsPage onBillPatient={billPatient} />}
      {tab === "billing" && (
        <BillingEntryForm
          prefill={billingPrefill}
          onPrefillConsumed={() => setBillingPrefill(null)}
          onBillPatient={billPatient}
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
    </main>
  );
}