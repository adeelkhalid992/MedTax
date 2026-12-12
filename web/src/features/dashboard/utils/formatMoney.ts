export function formatMoney(n: number, compact = false): string {
  if (compact && n >= 1000) {
    return `Rs ${(n / 1000).toLocaleString(undefined, { maximumFractionDigits: 1 })}k`;
  }
  return `Rs ${n.toLocaleString(undefined, { minimumFractionDigits: 0, maximumFractionDigits: 0 })}`;
}