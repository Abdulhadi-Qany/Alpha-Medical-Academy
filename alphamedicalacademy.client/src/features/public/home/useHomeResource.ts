import { useCallback, useEffect, useRef, useState, type DependencyList } from 'react';
import { errorMessage } from '../utils';

export type HomeResourceStatus = 'loading' | 'error' | 'ready';

export type HomeResource<T> =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'ready'; data: T };

const resourceCache = new Map<string, unknown>();

/** Clear the tab/section cache. Used by tests. */
export function clearHomeResourceCache(): void {
  resourceCache.clear();
}

/**
 * Loads one home section independently. Responses after unmount are ignored.
 * When `cacheKey` is set, a successful response is cached and reused.
 */
export function useHomeResource<T>(
  load: () => Promise<T>,
  options: { cacheKey?: string } = {},
): HomeResource<T> & { retry: () => void } {
  const { cacheKey } = options;
  const loadRef = useRef(load);
  loadRef.current = load;

  const [attempt, setAttempt] = useState(0);
  const key = `${cacheKey ?? 'default'}#${attempt}`;
  const [result, setResult] = useState<{ key: string; value: HomeResource<T> } | null>(() => {
    if (cacheKey && resourceCache.has(cacheKey)) {
      return { key, value: { status: 'ready', data: resourceCache.get(cacheKey) as T } };
    }
    return null;
  });

  useEffect(() => {
    if (cacheKey && resourceCache.has(cacheKey)) {
      queueMicrotask(() => {
        setResult({ key, value: { status: 'ready', data: resourceCache.get(cacheKey) as T } });
      });
      return;
    }
    let active = true;
    queueMicrotask(() => {
      if (active) setResult({ key, value: { status: 'loading' } });
    });
    loadRef.current()
      .then((data) => {
        if (!active) return;
        if (cacheKey) resourceCache.set(cacheKey, data);
        setResult({ key, value: { status: 'ready', data } });
      })
      .catch((error: unknown) => {
        if (!active) return;
        setResult({
          key,
          value: { status: 'error', message: errorMessage(error, 'This section could not be loaded.') },
        });
      });
    return () => {
      active = false;
    };
  }, [key, cacheKey]);

  const retry = useCallback(() => {
    if (cacheKey) resourceCache.delete(cacheKey);
    setResult(null);
    setAttempt((value) => value + 1);
  }, [cacheKey]);

  if (cacheKey && resourceCache.has(cacheKey)) {
    return { status: 'ready', data: resourceCache.get(cacheKey) as T, retry };
  }
  const value: HomeResource<T> = result?.key === key ? result.value : { status: 'loading' };
  return { ...value, retry };
}

// Keeps the dependency-list type imported for callers that want explicit keys.
export type HomeResourceDeps = DependencyList;
