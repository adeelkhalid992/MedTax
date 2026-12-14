import { useCallback, useEffect, useState } from "react";
import type { AppTab } from "@/components/layout/Sidebar";
import {
  initialAppTab,
  parseAppTabFromHash,
  sanitizeAppTab,
  writeAppTabHash,
} from "@/lib/appTabUrl";

export function useAppTab(admin: boolean) {
  const [tab, setTabState] = useState<AppTab>(() => initialAppTab(admin));

  useEffect(() => {
    const syncFromHash = () => {
      const fromHash = parseAppTabFromHash();
      setTabState(fromHash ? sanitizeAppTab(fromHash, admin) : "dashboard");
    };
    window.addEventListener("hashchange", syncFromHash);
    return () => window.removeEventListener("hashchange", syncFromHash);
  }, [admin]);

  useEffect(() => {
    setTabState((current) => sanitizeAppTab(current, admin));
  }, [admin]);

  const setTab = useCallback(
    (next: AppTab) => {
      const safe = sanitizeAppTab(next, admin);
      setTabState(safe);
      writeAppTabHash(safe);
    },
    [admin],
  );

  return { tab, setTab };
}