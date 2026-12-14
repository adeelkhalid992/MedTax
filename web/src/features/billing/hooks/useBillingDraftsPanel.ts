import { useCallback, useEffect, useRef, useState } from "react";
import { fetchBillingDraftsPage } from "../api";

const PAGE_SIZE = 10;

export function useBillingDraftsPanel(outletId: string, refreshToken = 0) {
  const [items, setItems] = useState<Awaited<ReturnType<typeof fetchBillingDraftsPage>>["items"]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const [loading, setLoading] = useState(false);
  const [loadingMore, setLoadingMore] = useState(false);
  const [error, setError] = useState("");
  const abortRef = useRef<AbortController | null>(null);

  const load = useCallback(
    async (pageToLoad: number, append: boolean) => {
      abortRef.current?.abort();
      const controller = new AbortController();
      abortRef.current = controller;
      if (append) setLoadingMore(true);
      else setLoading(true);
      setError("");
      try {
        const result = await fetchBillingDraftsPage(
          { outletId, page: pageToLoad, pageSize: PAGE_SIZE },
          controller.signal,
        );
        setTotalCount(result.totalCount);
        setPage(result.page);
        setItems((prev) => (append ? [...prev, ...result.items] : result.items));
      } catch (err) {
        if (err instanceof DOMException && err.name === "AbortError") return;
        setError("Could not load drafts");
        if (!append) {
          setItems([]);
          setTotalCount(0);
        }
      } finally {
        setLoading(false);
        setLoadingMore(false);
      }
    },
    [outletId],
  );

  useEffect(() => {
    setPage(1);
    void load(1, false);
  }, [load, refreshToken]);

  const loadMore = useCallback(() => {
    if (loading || loadingMore || items.length >= totalCount) return;
    void load(page + 1, true);
  }, [items.length, load, loading, loadingMore, page, totalCount]);

  return { items, totalCount, loading, loadingMore, error, loadMore, hasMore: items.length < totalCount };
}