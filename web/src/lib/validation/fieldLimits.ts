/** Keep in sync with Pakistan.Fiscal.Core.Validation.FieldLimits */
export const FIELD_LIMITS = {
  cnicDigits: 13,
  patientNameMax: 100,
  tenantUsernameMin: 3,
  tenantUsernameMax: 64,
  creditNoteReasonMax: 500,
  outletNameMin: 2,
  outletNameMax: 100,
  feeDecimalPlaces: 2,
  maxFee: 9_999_999.99,
  minFeeForFbr: 500,
  minConsultationPraPunjab: 1_500,
} as const;

export const FORM_HINTS = {
  cnic: "13 digits",
  fee: "Min Rs 500 for FBR",
  province: "Required for tax",
} as const;

export function digitsOnly(value: string): string {
  return value.replace(/\D/g, "");
}

export function sanitizeCnicInput(raw: string): string {
  return digitsOnly(raw).slice(0, FIELD_LIMITS.cnicDigits);
}

export function formatCnicInput(raw: string): string {
  const d = sanitizeCnicInput(raw);
  if (d.length <= 5) return d;
  if (d.length <= 12) return `${d.slice(0, 5)}-${d.slice(5)}`;
  return `${d.slice(0, 5)}-${d.slice(5, 12)}-${d.slice(12)}`;
}

export function isValidCnic(value: string): boolean {
  const d = digitsOnly(value);
  return d.length === FIELD_LIMITS.cnicDigits;
}