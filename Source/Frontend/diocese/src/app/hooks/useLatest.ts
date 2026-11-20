import { useEffect, useRef, type RefObject } from 'react'

/** A ref that always holds the latest value, so a long-lived listener (a document handler an effect adds once) calls the current function without the effect re-running on every render. */
export function useLatest<T>(value: T): RefObject<T> {
  const ref = useRef(value)
  useEffect(() => {
    ref.current = value
  })
  return ref
}
