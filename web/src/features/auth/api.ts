import { apiFetch, setAuthExpiresUtc, setAuthToken, setOutletId, setUserRole } from "@/lib/api";

export type LoginResponse = {
  accessToken: string;
  expiresAtUtc: string;
  tenantId: string;
  outletId: string;
  role: string;
};

export async function login(username: string, password: string, tenantSlug = "demo-medical") {
  const res = await apiFetch("/api/v1/auth/login", {
    method: "POST",
    body: JSON.stringify({ username, password, tenantSlug }),
  });
  const data = (await res.json()) as LoginResponse;
  setAuthToken(data.accessToken);
  setAuthExpiresUtc(data.expiresAtUtc);
  setOutletId(data.outletId);
  setUserRole(data.role);
  return data;
}

export async function changePassword(currentPassword: string, newPassword: string): Promise<void> {
  await apiFetch("/api/v1/auth/password", {
    method: "PUT",
    body: JSON.stringify({ currentPassword, newPassword }),
  });
}