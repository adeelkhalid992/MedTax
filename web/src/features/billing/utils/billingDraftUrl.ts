export function parseBillingDraftIdFromLocation(): string | null {
  const hash = window.location.hash.replace(/^#\/?/, "");
  const queryStart = hash.indexOf("?");
  if (queryStart < 0) return null;
  const params = new URLSearchParams(hash.slice(queryStart + 1));
  const draft = params.get("draft")?.trim();
  return draft && draft.length > 0 ? draft : null;
}

export function writeBillingDraftIdToUrl(draftId: string | null) {
  const tab = window.location.hash.replace(/^#\/?/, "").split("?")[0] || "billing";
  const base = tab === "billing" || tab === "" ? "billing" : tab;
  const url = new URL(window.location.href);
  url.hash = draftId ? `${base}?draft=${encodeURIComponent(draftId)}` : base;
  const next = url.toString();
  if (next !== window.location.href) {
    window.history.replaceState(null, "", next);
  }
}