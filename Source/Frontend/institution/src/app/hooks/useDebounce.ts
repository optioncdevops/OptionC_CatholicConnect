import { useEffect, useState } from 'react'

/** The value, delayed until it stops changing for `delayMs`. */
export function useDebounce<T>(value: T, delayMs: number): T {
  const [debounced, setDebounced] = useState(value)
  useEffect(() => {
    const id = globalThis.setTimeout(() => { setDebounced(value) }, delayMs)
    return () => { globalThis.clearTimeout(id) }
  }, [value, delayMs])
  return debounced
}
