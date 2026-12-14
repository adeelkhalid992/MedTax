export function formatRelativeUpdatedUtc(isoUtc: string): string {
  const then = Date.parse(isoUtc);
  if (Number.isNaN(then)) return "recently";
  const diffSec = Math.round((Date.now() - then) / 1000);
  const abs = Math.abs(diffSec);
  if (abs < 60) return "just now";
  if (abs < 3600) return `${Math.floor(abs / 60)} min ago`;
  if (abs < 86400) return `${Math.floor(abs / 3600)} hr ago`;
  return `${Math.floor(abs / 86400)} days ago`;
}