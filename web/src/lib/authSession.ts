export const AUTH_STORAGE = {
  token: "hospital_fbr_token",
  outlet: "hospital_fbr_outlet",
  role: "hospital_fbr_role",
  expiresUtc: "hospital_fbr_token_expires_utc",
} as const;

type AuthSessionListener = () => void;

const listeners = new Set<AuthSessionListener>();

let expiryTimer: ReturnType<typeof setTimeout> | undefined;
let crossTabSyncInstalled = false;

export function subscribeAuthSessionEnd(listener: AuthSessionListener): () => void {
  listeners.add(listener);
  return () => listeners.delete(listener);
}

function notifyAuthSessionEnd() {
  for (const listener of listeners) {
    listener();
  }
}

export function clearAuthStorage() {
  for (const key of Object.values(AUTH_STORAGE)) {
    localStorage.removeItem(key);
  }
}

export function clearAuthExpiryTimer() {
  if (expiryTimer !== undefined) {
    clearTimeout(expiryTimer);
    expiryTimer = undefined;
  }
}

export function getStoredTokenExpiresUtc(): string | null {
  return localStorage.getItem(AUTH_STORAGE.expiresUtc);
}

export function scheduleAuthExpiry(expiresAtUtc: string | null) {
  clearAuthExpiryTimer();
  if (!expiresAtUtc) return;

  const expiresMs = Date.parse(expiresAtUtc);
  if (Number.isNaN(expiresMs)) return;

  const delayMs = expiresMs - Date.now();
  if (delayMs <= 0) {
    endAuthSession();
    return;
  }

  expiryTimer = setTimeout(() => endAuthSession(), delayMs);
}

/** Clears credentials in this tab and notifies listeners; other tabs react via `storage`. */
export function endAuthSession() {
  const hadSession =
    localStorage.getItem(AUTH_STORAGE.token) !== null ||
    localStorage.getItem(AUTH_STORAGE.expiresUtc) !== null;

  clearAuthExpiryTimer();
  clearAuthStorage();
  if (hadSession) {
    notifyAuthSessionEnd();
  }
}

export function initAuthSessionCrossTabSync() {
  if (crossTabSyncInstalled || typeof window === "undefined") return;
  crossTabSyncInstalled = true;

  window.addEventListener("storage", (event) => {
    if (event.key !== AUTH_STORAGE.token || event.newValue !== null) return;
    clearAuthExpiryTimer();
    clearAuthStorage();
    notifyAuthSessionEnd();
  });
}