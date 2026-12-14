import type { Patient } from "@/features/patients/api";

export type NewInvoicePrefill = {
  patient: Patient;
  nonce: number;
};

export type NewInvoicePageProps = {
  prefill?: NewInvoicePrefill | null;
  onPrefillConsumed?: () => void;
  onBillPatient?: (patient: Patient) => void;
  printRequestNonce?: number;
};

export type CreatedInvoiceSummary = {
  invoiceNumber: string;
  fiscalStatus: number;
  fbrIrn?: string | null;
};