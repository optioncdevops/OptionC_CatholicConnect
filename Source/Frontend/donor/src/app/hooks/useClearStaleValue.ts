import { useEffect } from 'react'

/**
 * Calls `clear` when a value is still set (`hasValue`) but no longer belongs (`isStale`): a dependent select such as a state that is
 * not in the country chosen afterwards. The caller decides what stale means and how to clear.
 */
export function useClearStaleValue(isStale: boolean, hasValue: boolean, clear: () => void): void {
  useEffect(() => {
    if (hasValue && isStale) clear()
  }, [isStale, hasValue, clear])
}
