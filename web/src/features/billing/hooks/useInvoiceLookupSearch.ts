import { useCallback, useEffect, useRef, useState } from "react";
import {
  fetchBillingLedgerPage,
  type BillingLedgerPageResult,
  type BillingLedgerRow,
} from "@/features/reports/api";

const DEBOUNCE_MS = 300;
const PAGE_SIZE = 10;
const MIN_QUERY_LENGTH = 2;

function isAbortError(error: unknown): boolean {
  return error instanceof DOMException && error.name === "AbortError";
}

export function useInvoiceLookupSearch() {
  const [query, setQuery] = useState("");
  const [debouncedQuery, setDebouncedQuery] = useState("");
  const [items, setItems] = useState<BillingLedgerRow[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const [loading, setLoading] = useState(false);
  const [loadingMore, setLoadingMore] = useState(false);
  const [error, setError] = useState("");

  const abortRef = useRef<AbortController | null>(null);
  const requestIdRef = useRef(0);

  useEffect(() => {
    const handle = window.setTimeout(() => setDebouncedQuery(query.trim()), DEBOUNCE_MS);
    return () => window.clearTimeout(handle);
  }, [query]);

  const runSearch = useCallback(async (search: string, pageToLoad: number, append: boolean) => {
    if (search.length < MIN_QUERY_LENGTH) {
      abortRef.current?.abort();
      setItems([]);
      setTotalCount(0);
      setPage(1);
      setLoading(false);
      setLoadingMore(false);
      setError("");
      return;
    }

    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;
    const requestId = ++requestIdRef.current;

    if (append) setLoadingMore(true);
    else setLoading(true);
    setError("");

    try {
      const result: BillingLedgerPageResult = await fetchBillingLedgerPage(
        { search, page: pageToLoad, pageSize: PAGE_SIZE, includeDrafts: true },
        controller.signal,
      );
      if (requestId !== requestIdRef.current) return;

      setTotalCount(result.totalCount);
      setPage(result.page);
      setItems((prev) => (append ? [...prev, ...result.items] : result.items));
    } catch (err) {
      if (isAbortError(err) || requestId !== requestIdRef.current) return;
      setError("Could not search invoices");
      if (!append) {
        setItems([]);
        setTotalCount(0);
      }
    } finally {
      if (requestId === requestIdRef.current) {
        setLoading(false);
        setLoadingMore(false);
      }
    }
  }, []);

  useEffect(() => {
    setPage(1);
    void runSearch(debouncedQuery, 1, false);
  }, [debouncedQuery, runSearch]);

  const loadMore = useCallback(() => {
    if (loading || loadingMore) return;
    if (items.length >= totalCount) return;
    if (debouncedQuery.length < MIN_QUERY_LENGTH) return;
    void runSearch(debouncedQuery, page + 1, true);
  }, [debouncedQuery, items.length, loading, loadingMore, page, runSearch, totalCount]);

  const hasMore = items.length < totalCount;
  return {
    query,
    setQuery,
    items,
    totalCount,
    loading,
    loadingMore,
    error,
    hasMore,
    loadMore,
    minQueryLength: MIN_QUERY_LENGTH,
  };
}