export type ReportsNavigation = {
  nonce: number;
  from?: string;
  to?: string;
  outletId?: string;
  patientId?: string;
  ledgerSearch?: string;
  ledgerFailureFilter?: "fbr" | "fbr-pending" | "pra" | "action-needed";
  praLogFailuresOnly?: boolean;
  fiscalLogFailuresOnly?: boolean;
  scrollTo?: "ledger" | "pra-log" | "fiscal-log";
  reportsTab?: "ledger" | "compliance" | "services";
};