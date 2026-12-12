import { useCallback, useEffect, useState } from "react";
import {
  getStoredTokenExpiresUtc,
  initAuthSessionCrossTabSync,
  scheduleAuthExpiry,
  subscribeAuthSessionEnd,
} from "@/lib/authSession";
import { getAuthToken, logout } from "@/lib/api";

export function useAuthSession() {
  const [isAuthenticated, setIsAuthenticated] = useState(() => !!getAuthToken());

  useEffect(() => {
    initAuthSessionCrossTabSync();
    scheduleAuthExpiry(getStoredTokenExpiresUtc());
    return subscribeAuthSessionEnd(() => setIsAuthenticated(false));
  }, []);

  useEffect(() => {
    if (isAuthenticated) {
      scheduleAuthExpiry(getStoredTokenExpiresUtc());
    }
  }, [isAuthenticated]);

  const markLoggedIn = useCallback(() => {
    setIsAuthenticated(true);
    scheduleAuthExpiry(getStoredTokenExpiresUtc());
  }, []);

  const signOut = useCallback(() => {
    logout();
    setIsAuthenticated(false);
  }, []);

  return { isAuthenticated, markLoggedIn, signOut };
}