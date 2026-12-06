import { apiFetch } from "@/lib/api";

export type FbrSettings = {
  useSandbox: boolean;
  sandboxTokenReady: boolean;
  productionTokenReady: boolean;
  sandboxTokenExpiresAt?: string | null;
  productionTokenExpiresAt?: string | null;
  activeTokenExpiresAt?: string | null;
  activeTokenAlert?: string | null;
};

/** @deprecated prefer fetchFbrSettings */
export type FbrSandboxSettings = {
  useSandbox: boolean;
  sandboxTokenReady: boolean;
};

export async function fetchFbrSettings(): Promise<FbrSettings> {
  const res = await apiFetch("/api/v1/settings/fbr");
  return res.json();
}

export async function fetchFbrSandboxSettings(): Promise<FbrSandboxSettings> {
  const res = await apiFetch("/api/v1/settings/fbr-sandbox");
  return res.json();
}

export async function saveFbrSandboxToken(token: string, expiresAt?: string): Promise<void> {
  await apiFetch("/api/v1/settings/fbr-sandbox-token", {
    method: "PUT",
    body: JSON.stringify({ token, expiresAt: expiresAt || null }),
  });
}

export async function saveFbrProductionToken(token: string, expiresAt?: string): Promise<void> {
  await apiFetch("/api/v1/settings/fbr-production-token", {
    method: "PUT",
    body: JSON.stringify({ token, expiresAt: expiresAt || null }),
  });
}

export async function saveFbrEnvironment(useSandbox: boolean): Promise<void> {
  await apiFetch("/api/v1/settings/fbr-environment", {
    method: "PUT",
    body: JSON.stringify({ useSandbox }),
  });
}