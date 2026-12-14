import { apiFetch, getOutletId } from "@/lib/api";

export type BillingLineInput = {
  description: string;
  quantity: number;
  rate: number;
  hsCode?: string;
  lineType?: number;
};

export type BillingLineDetail = {
  id: string;
  description: string;
  quantity: number;
  rate: number;
  amount: number;
  taxRatePercent: number;
  taxAmount: number;
  hsCode: string;
  lineType: number;
  creditRemainingQuantity: number;
};

export type BillingDetail = {
  id: string;
  invoiceNumber: string;
  invoiceDate: string | null;
  lifecycleStatus: number;
  updatedAtUtc: string;
  rowVersion: string | null;
  patientId: string;
  patientName: string;
  mrNumber: string;
  subtotal: number;
  taxAmount: number;
  grandTotal: number;
  fiscalStatus: number;
  fbrIrn?: string | null;
  invoicePraFailed?: boolean | null;
  hasCreditNote: boolean;
  creditNoteCount: number;
  totalCreditedGrandTotal: number;
  canIssueMoreCredit: boolean;
  creditNoteNumber?: string | null;
  creditNoteSubtotal?: number | null;
  creditNoteTaxAmount?: number | null;
  creditNoteGrandTotal?: number | null;
  creditNoteFiscalStatus?: number | null;
  creditNotePraFailed?: boolean | null;
  lines: BillingLineDetail[];
};

export type CreditNoteResult = {
  id: string;
  creditNoteNumber: string;
  fiscalStatus: number;
};

export type BillingInvoice = Pick<
  BillingDetail,
  "id" | "invoiceNumber" | "invoiceDate" | "subtotal" | "taxAmount" | "grandTotal" | "fiscalStatus" | "fbrIrn" | "patientId"
>;

export type BillingDraftPageResult = {
  items: Array<{
    id: string;
    invoiceNumber: string;
    patientId: string;
    patientName: string;
    grandTotal: number;
    updatedAtUtc: string;
    rowVersion: string;
  }>;
  totalCount: number;
  page: number;
  pageSize: number;
};

function mapBillingLines(lines: BillingLineInput[]) {
  return lines.map((l) => ({
    description: l.description,
    quantity: l.quantity,
    rate: l.rate,
    hsCode: l.hsCode ?? "998314",
    lineType: l.lineType ?? 1,
  }));
}

export async function saveBillingDraft(
  patientId: string,
  lines: BillingLineInput[],
  outletId?: string,
): Promise<BillingInvoice> {
  const res = await apiFetch("/api/v1/billings/drafts", {
    method: "POST",
    body: JSON.stringify({
      patientId,
      outletId: outletId ?? getOutletId(),
      lines: mapBillingLines(lines),
    }),
  });
  return res.json();
}

export async function updateBillingDraft(
  id: string,
  patientId: string,
  lines: BillingLineInput[],
  rowVersion: string,
  outletId?: string,
): Promise<BillingInvoice> {
  const res = await apiFetch(`/api/v1/billings/${id}/draft`, {
    method: "PUT",
    body: JSON.stringify({
      patientId,
      outletId: outletId ?? getOutletId(),
      lines: mapBillingLines(lines),
      rowVersion,
    }),
  });
  return res.json();
}

export async function deleteBillingDraft(id: string): Promise<void> {
  await apiFetch(`/api/v1/billings/${id}/draft`, { method: "DELETE" });
}

export async function finalizeBilling(
  id: string,
  options: {
    submitToFbr?: boolean;
    submitToProvincial?: boolean;
    invoiceDate?: string;
  } = {},
): Promise<BillingInvoice> {
  const res = await apiFetch(`/api/v1/billings/${id}/finalize`, {
    method: "POST",
    body: JSON.stringify({
      submitToFbr: options.submitToFbr ?? false,
      submitToProvincial: options.submitToProvincial ?? true,
      invoiceDate: options.invoiceDate ?? null,
    }),
  });
  return res.json();
}

export async function fetchBillingDraftsPage(
  params: { outletId?: string; page?: number; pageSize?: number },
  signal?: AbortSignal,
): Promise<BillingDraftPageResult> {
  const q = new URLSearchParams();
  if (params.outletId) q.set("outletId", params.outletId);
  q.set("page", String(params.page ?? 1));
  q.set("pageSize", String(params.pageSize ?? 10));
  const res = await apiFetch(`/api/v1/billings/drafts/page?${q}`, { signal });
  return res.json();
}

export async function createBilling(
  patientId: string,
  lines: BillingLineInput[],
  options: {
    submitToFbr?: boolean;
    submitToProvincial?: boolean;
    invoiceDate?: string;
    outletId?: string;
  } = {},
): Promise<BillingInvoice> {
  const outletId = options.outletId ?? getOutletId();
  const res = await apiFetch("/api/v1/billings", {
    method: "POST",
    body: JSON.stringify({
      patientId,
      outletId,
      invoiceDate: options.invoiceDate ?? null,
      lines: lines.map((l) => ({
        description: l.description,
        quantity: l.quantity,
        rate: l.rate,
        hsCode: l.hsCode ?? "998314",
        lineType: l.lineType ?? 1,
      })),
      submitToFbr: options.submitToFbr ?? false,
      submitToProvincial: options.submitToProvincial ?? true,
    }),
  });
  return res.json();
}

export async function getBillingDetail(id: string): Promise<BillingDetail> {
  const res = await apiFetch(`/api/v1/billings/${id}`);
  return res.json();
}

export async function getBillingByInvoiceNumber(invoiceNumber: string): Promise<BillingDetail> {
  const res = await apiFetch(`/api/v1/billings/by-invoice/${encodeURIComponent(invoiceNumber)}`);
  return res.json();
}

export async function getBilling(id: string): Promise<BillingInvoice> {
  return getBillingDetail(id);
}

export type CreditNoteLineInput = {
  billingLineId: string;
  quantity: number;
};

export async function createCreditNote(
  billingId: string,
  reason: string,
  lines?: CreditNoteLineInput[],
): Promise<CreditNoteResult> {
  const res = await apiFetch(`/api/v1/billings/${billingId}/credit-note`, {
    method: "POST",
    body: JSON.stringify({ reason, lines: lines ?? null }),
  });
  return res.json();
}

export async function retryFbrPosting(billingId: string): Promise<void> {
  await apiFetch(`/api/v1/billings/${billingId}/retry-fbr`, { method: "POST" });
}

export async function retryPraPosting(billingId: string): Promise<void> {
  await apiFetch(`/api/v1/billings/${billingId}/retry-pra`, { method: "POST" });
}

export async function retryCreditFbrPosting(billingId: string): Promise<void> {
  await apiFetch(`/api/v1/billings/${billingId}/credit-note/retry-fbr`, { method: "POST" });
}

export async function retryCreditPraPosting(billingId: string): Promise<void> {
  await apiFetch(`/api/v1/billings/${billingId}/credit-note/retry-pra`, { method: "POST" });
}