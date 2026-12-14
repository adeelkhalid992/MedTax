import type { ServiceLineDraft } from "../types/serviceLineDraft";

export function emptyServiceLine(): ServiceLineDraft {
  return {
    catalogServiceId: "",
    description: "",
    quantity: 1,
    rate: "",
    hsCode: "998314",
    lineType: 1,
  };
}