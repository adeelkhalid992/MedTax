import type { BillingDetail } from "../api";
import type { ServiceLineDraft } from "../types/serviceLineDraft";

export function billingDetailToServiceLines(detail: BillingDetail): ServiceLineDraft[] {
  if (detail.lines.length === 0) {
    return [{ description: "", quantity: 1, rate: "", hsCode: "998314", lineType: 1, catalogServiceId: "" }];
  }
  return detail.lines.map((l) => ({
    catalogServiceId: "",
    description: l.description,
    quantity: l.quantity,
    rate: String(l.rate),
    hsCode: l.hsCode,
    lineType: l.lineType ?? 1,
  }));
}