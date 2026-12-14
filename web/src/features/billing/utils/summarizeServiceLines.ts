import { lineAmount } from "../lib/billingCalculations";
import type { ServiceLineDraft } from "../types/serviceLineDraft";

export type ServiceLinesSummary = {
  itemCount: number;
  totalQuantity: number;
  totalAmount: number;
};

export function summarizeValidServiceLines(lines: readonly ServiceLineDraft[]): ServiceLinesSummary {
  let itemCount = 0;
  let totalQuantity = 0;
  let totalAmount = 0;

  for (const line of lines) {
    if (!line.description.trim()) continue;
    const quantity = Math.max(1, line.quantity);
    const rate = Number.parseFloat(line.rate) || 0;
    itemCount += 1;
    totalQuantity += quantity;
    totalAmount += lineAmount(rate, quantity);
  }

  return { itemCount, totalQuantity, totalAmount };
}