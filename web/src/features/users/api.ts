import { apiFetch, getOutletId } from "@/lib/api";

export type TenantUserAccount = {
  id: string;
  defaultOutletId: string;
  username: string;
  role: string;
  isActive: boolean;
};

export async function fetchTenantUsers(includeInactive = true): Promise<TenantUserAccount[]> {
  const res = await apiFetch(`/api/v1/users?includeInactive=${includeInactive}`);
  return res.json();
}

export async function createTenantUser(
  username: string,
  password: string,
  role: "Admin" | "BillingClerk" = "Admin",
): Promise<TenantUserAccount> {
  const outletId = getOutletId();
  const res = await apiFetch("/api/v1/users", {
    method: "POST",
    body: JSON.stringify({
      username,
      password,
      role,
      defaultOutletId: outletId ?? "00000000-0000-0000-0000-000000000000",
    }),
  });
  return res.json();
}

export async function updateTenantUser(
  id: string,
  payload: { role: string; isActive: boolean; newPassword?: string },
): Promise<TenantUserAccount> {
  const outletId = getOutletId();
  const res = await apiFetch(`/api/v1/users/${id}`, {
    method: "PUT",
    body: JSON.stringify({
      role: payload.role,
      defaultOutletId: outletId ?? "00000000-0000-0000-0000-000000000000",
      isActive: payload.isActive,
      newPassword: payload.newPassword?.trim() || null,
    }),
  });
  return res.json();
}