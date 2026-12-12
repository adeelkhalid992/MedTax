const STALE_MS = 2 * 60 * 60 * 1000;

export function outboxBacklogDetail(
  pendingCount: number,
  lastDispatchUtc: string | null | undefined,
): string {
  if (pendingCount <= 0) return "";
  if (!lastDispatchUtc) {
    return `${pendingCount} message${pendingCount === 1 ? "" : "s"} waiting`;
  }
  const last = Date.parse(lastDispatchUtc);
  if (!Number.isFinite(last)) {
    return `${pendingCount} message${pendingCount === 1 ? "" : "s"} waiting`;
  }
  const ageMs = Date.now() - last;
  if (ageMs >= STALE_MS) {
    return `${pendingCount} message${pendingCount === 1 ? "" : "s"} older than 2 hours`;
  }
  return `${pendingCount} message${pendingCount === 1 ? "" : "s"} waiting`;
}