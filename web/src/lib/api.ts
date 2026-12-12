import { AUTH_STORAGE, endAuthSession, scheduleAuthExpiry } from "./authSession";

function resolveApiBase(): string {
  const raw = import.meta.env.VITE_API_URL;
  if (typeof raw === "string" && raw.trim() !== "") {
    return raw.trim().replace(/\/$/, "");
  }
  return import.meta.env.DEV ? "http://localhost:5080" : "";
}

export const API_BASE = resolveApiBase();
const API = API_BASE;

function tokenIsExpired(): boolean {
  const raw = localStorage.getItem(AUTH_STORAGE.expiresUtc);
  if (!raw) return false;
  const expiresMs = Date.parse(raw);
  if (Number.isNaN(expiresMs)) return false;
  return Date.now() >= expiresMs;
}

function readAuthToken(): string | null {
  return localStorage.getItem(AUTH_STORAGE.token);
}

export function getAuthToken(): string | null {
  const token = readAuthToken();
  if (!token) return null;
  if (tokenIsExpired()) {
    endAuthSession();
    return null;
  }
  return token;
}

export function setAuthToken(token: string | null) {
  if (token) localStorage.setItem(AUTH_STORAGE.token, token);
  else localStorage.removeItem(AUTH_STORAGE.token);
}

export function setAuthExpiresUtc(expiresAtUtc: string | null) {
  if (expiresAtUtc) localStorage.setItem(AUTH_STORAGE.expiresUtc, expiresAtUtc);
  else localStorage.removeItem(AUTH_STORAGE.expiresUtc);
  scheduleAuthExpiry(expiresAtUtc);
}

export function setOutletId(outletId: string | null) {
  if (outletId) localStorage.setItem(AUTH_STORAGE.outlet, outletId);
  else localStorage.removeItem(AUTH_STORAGE.outlet);
}

export function setUserRole(role: string | null) {
  if (role) localStorage.setItem(AUTH_STORAGE.role, role);
  else localStorage.removeItem(AUTH_STORAGE.role);
}

export function getUserRole(): string | null {
  return localStorage.getItem(AUTH_STORAGE.role);
}

export function isTenantAdmin(): boolean {
  return getUserRole() === "Admin";
}

export function logout() {
  endAuthSession();
}

export function getOutletId(): string {
  return (
    localStorage.getItem(AUTH_STORAGE.outlet) ??
    import.meta.env.VITE_OUTLET_ID ??
    "22222222-2222-2222-2222-222222222222"
  );
}

function isLoginPath(path: string): boolean {
  return path.startsWith("/api/v1/auth/login");
}

function buildAuthHeaders(initHeaders?: HeadersInit): { headers: Headers; bearerSent: boolean } {
  const headers = new Headers(initHeaders);
  if (!headers.has("Content-Type")) {
    headers.set("Content-Type", "application/json");
  }

  const token = getAuthToken();
  let bearerSent = false;
  if (token) {
    headers.set("Authorization", `Bearer ${token}`);
    bearerSent = true;
  } else {
    const tenant = import.meta.env.VITE_TENANT_ID;
    const outlet = import.meta.env.VITE_OUTLET_ID;
    if (tenant) headers.set("X-Tenant-Id", tenant);
    if (outlet) headers.set("X-Outlet-Id", outlet);
  }

  return { headers, bearerSent };
}

async function handleResponseAuth(res: Response, path: string, bearerSent: boolean) {
  if (res.status === 401 && bearerSent && !isLoginPath(path)) {
    endAuthSession();
  }
}

export async function apiFetch(path: string, init: RequestInit = {}) {
  const { headers, bearerSent } = buildAuthHeaders(init.headers);
  const res = await fetch(`${API}${path}`, { ...init, headers });
  await handleResponseAuth(res, path, bearerSent);
  if (!res.ok) throw new Error(await res.text());
  return res;
}

/** Authenticated fetch for non-JSON bodies (e.g. CSV download). */
export async function apiFetchRaw(path: string, init: RequestInit = {}) {
  const { headers, bearerSent } = buildAuthHeaders(init.headers);
  headers.delete("Content-Type");
  const res = await fetch(`${API}${path}`, { ...init, headers });
  await handleResponseAuth(res, path, bearerSent);
  if (!res.ok) throw new Error(await res.text());
  return res;
}