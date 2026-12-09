function resolveApiBase(): string {
  const raw = import.meta.env.VITE_API_URL;
  if (typeof raw === "string" && raw.trim() !== "") {
    return raw.trim().replace(/\/$/, "");
  }
  return import.meta.env.DEV ? "http://localhost:5080" : "";
}

export const API_BASE = resolveApiBase();
const API = API_BASE;

export function getAuthToken(): string | null {
  return localStorage.getItem("hospital_fbr_token");
}

const OUTLET_KEY = "hospital_fbr_outlet";
const ROLE_KEY = "hospital_fbr_role";

export function setAuthToken(token: string | null) {
  if (token) localStorage.setItem("hospital_fbr_token", token);
  else localStorage.removeItem("hospital_fbr_token");
}

export function setOutletId(outletId: string | null) {
  if (outletId) localStorage.setItem(OUTLET_KEY, outletId);
  else localStorage.removeItem(OUTLET_KEY);
}

export function setUserRole(role: string | null) {
  if (role) localStorage.setItem(ROLE_KEY, role);
  else localStorage.removeItem(ROLE_KEY);
}

export function getUserRole(): string | null {
  return localStorage.getItem(ROLE_KEY);
}

export function isTenantAdmin(): boolean {
  return getUserRole() === "Admin";
}

export function logout() {
  setAuthToken(null);
  setOutletId(null);
  setUserRole(null);
}

export function getOutletId(): string {
  return (
    localStorage.getItem(OUTLET_KEY) ??
    import.meta.env.VITE_OUTLET_ID ??
    "22222222-2222-2222-2222-222222222222"
  );
}

export async function apiFetch(path: string, init: RequestInit = {}) {
  const headers = new Headers(init.headers);
  headers.set("Content-Type", "application/json");
  const token = getAuthToken();
  if (token) headers.set("Authorization", `Bearer ${token}`);
  const tenant = import.meta.env.VITE_TENANT_ID;
  const outlet = import.meta.env.VITE_OUTLET_ID;
  if (!token && tenant) headers.set("X-Tenant-Id", tenant);
  if (!token && outlet) headers.set("X-Outlet-Id", outlet);
  const res = await fetch(`${API}${path}`, { ...init, headers });
  if (!res.ok) throw new Error(await res.text());
  return res;
}