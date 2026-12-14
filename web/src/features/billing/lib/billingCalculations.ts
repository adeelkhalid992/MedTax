import { FIELD_LIMITS } from "@/lib/validation/fieldLimits";

export type BillingLineDraft = {
  description: string;
  quantity: number;
  rate: number;
};

function roundMoney(value: number): number {
  return Math.round(value * 100) / 100;
}

export function provincialTaxRatePercent(province: string): number {
  return province.toLowerCase() === "punjab" ? 16 : 0;
}

export function computeBillingTotals(lines: BillingLineDraft[], patientProvince: string) {
  const taxRate = provincialTaxRatePercent(patientProvince);
  let subtotal = 0;
  let tax = 0;
  for (const line of lines) {
    const amount = roundMoney(line.rate * line.quantity);
    const lineTax =
      taxRate > 0 && amount >= FIELD_LIMITS.minConsultationPraPunjab
        ? roundMoney((amount * taxRate) / 100)
        : 0;
    subtotal += amount;
    tax += lineTax;
  }
  const grandTotal = roundMoney(subtotal + tax);
  return { subtotal, tax, grandTotal };
}

export function requiresFbrPosting(grandTotal: number): boolean {
  return grandTotal >= FIELD_LIMITS.minFeeForFbr;
}

export function lineAmount(rate: number, quantity: number): number {
  return roundMoney(rate * quantity);
}