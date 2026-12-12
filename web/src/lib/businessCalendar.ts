const KARACHI_TZ = "Asia/Karachi";

/** Calendar date yyyy-MM-dd in Pakistan (business "today"). */
export function todayInPakistan(): string {
  return new Intl.DateTimeFormat("en-CA", { timeZone: KARACHI_TZ }).format(new Date());
}

/** Add days to a yyyy-MM-dd string (calendar math, no browser TZ). */
export function addDaysIso(iso: string, days: number): string {
  const [y, m, d] = iso.split("-").map(Number);
  if (!y || !m || !d) return iso;
  const utc = Date.UTC(y, m - 1, d + days);
  const nd = new Date(utc);
  const yy = nd.getUTCFullYear();
  const mm = String(nd.getUTCMonth() + 1).padStart(2, "0");
  const dd = String(nd.getUTCDate()).padStart(2, "0");
  return `${yy}-${mm}-${dd}`;
}

/** Day-of-month label for chart axis (from yyyy-MM-dd). */
export function dayOfMonthLabel(iso: string): string {
  const day = Number(iso.slice(8, 10));
  return Number.isFinite(day) ? String(day) : iso;
}