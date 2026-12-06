import { apiFetch, getOutletId, setOutletId } from "@/lib/api";

export type TenantOutlet = {
  id: string;
  name: string;
};

export type TenantOutletAdmin = TenantOutlet & {
  isActive: boolean;
};

export async function fetchTenantOutlets(): Promise<TenantOutlet[]> {
  const res = await apiFetch("/api/v1/outlets");
  return res.json();
}

export async function fetchTenantOutletsAdmin(): Promise<TenantOutletAdmin[]> {
  const res = await apiFetch("/api/v1/outlets?includeInactive=true");
  return res.json();
}

export async function createOutlet(name: string): Promise<TenantOutletAdmin> {
  const res = await apiFetch("/api/v1/outlets", {
    method: "POST",
    body: JSON.stringify({ name }),
  });
  return res.json();
}

export async function updateOutlet(
  id: string,
  payload: { name: string; isActive: boolean },
): Promise<TenantOutletAdmin> {
  const res = await apiFetch(`/api/v1/outlets/${id}`, {
    method: "PUT",
    body: JSON.stringify(payload),
  });
  return res.json();
}

export function getBillingOutletId(): string {
  return getOutletId();
}

export function setBillingOutletId(outletId: string) {
  setOutletId(outletId);
}