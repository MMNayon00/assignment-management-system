// "use client" marks this as browser-side code. Anything using React state, effects
// or browser APIs needs it — Next.js renders components on the server by default.
"use client";

import { useCallback, useEffect, useState } from "react";
import { ApiError } from "@/lib/api";

interface QueryState<T> {
  data: T | null;
  loading: boolean;
  error: string | null;
  reload: () => void;
}

/**
 * Minimal data-fetching hook that surfaces the three states every view needs
 * (loading, error, data) and re-runs whenever a dependency in `deps` changes.
 */
export function useQuery<T>(fetcher: () => Promise<T>, deps: unknown[]): QueryState<T> {
  const [data, setData] = useState<T | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  // A counter with no meaning of its own: bumping it changes the effect's dependency
  // list, which is what makes reload() re-run the fetch.
  const [nonce, setNonce] = useState(0);

  const reload = useCallback(() => setNonce((n) => n + 1), []);

  // Runs after render, and again whenever a dependency changes.
  useEffect(() => {
    // Guards against a race: if the component unmounts (or the deps change and a newer
    // fetch starts) while this request is in flight, its result must not be written to
    // state. The cleanup below flips this flag.
    let cancelled = false;
    setLoading(true);
    setError(null);
    fetcher()
      .then((result) => {
        if (!cancelled) setData(result);
      })
      .catch((err) => {
        if (cancelled) return;
        setError(err instanceof ApiError ? err.message : "Failed to load data.");
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });
    // Cleanup, run by React before the next effect and on unmount.
    return () => {
      cancelled = true;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [...deps, nonce]);

  return { data, loading, error, reload };
}
