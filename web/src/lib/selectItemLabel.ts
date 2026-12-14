/** Resolve human-readable label for a select value (Base UI shows raw value without a render fn). */
export function selectItemLabel<T extends { id: string; name: string }>(
  items: readonly T[],
  value: string | null | undefined,
  fallback: string,
): string {
  if (!value) return fallback;
  return items.find((item) => item.id === value)?.name ?? fallback;
}