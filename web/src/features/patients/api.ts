import { apiFetch } from "@/lib/api";

export type Patient = { id: string; mrNumber: string; name: string; province: string };

export type PatientBillingSummary = {
  id: string;
  invoiceNumber: string;
  invoiceDate: string;
  grandTotal: number;
  fiscalStatus: number;
};

export async function searchPatients(q: string): Promise<Patient[]> {
  const res = await apiFetch(`/api/v1/patients?q=${encodeURIComponent(q)}`);
  return res.json();
}

export async function fetchPatientBillings(patientId: string, limit = 20): Promise<PatientBillingSummary[]> {
  const res = await apiFetch(`/api/v1/patients/${patientId}/billings?limit=${limit}`);
  return res.json();
}

export async function getPatient(id: string): Promise<Patient> {
  const res = await apiFetch(`/api/v1/patients/${id}`);
  return res.json();
}

export async function fetchRecentPatients(limit = 20): Promise<Patient[]> {
  const res = await apiFetch(`/api/v1/patients/recent?limit=${limit}`);
  return res.json();
}

export async function registerPatient(body: {
  name: string;
  cnic?: string;
  phone?: string;
  province: string;
  district: string;
  address?: string;
}): Promise<Patient> {
  const res = await apiFetch("/api/v1/patients", { method: "POST", body: JSON.stringify(body) });
  return res.json();
}