import { useCallback, useEffect, useRef, useState } from 'react'
import { cn } from '@app/utilities/cn'
import { Tooltip } from './Tooltip'

export interface TruncatedTextProps {
  /** The text; when its box is too narrow it ends with an ellipsis. */
  children: string
  /** Classes of the text box (colour, size). The box already truncates and fills its parent. */
  className?: string
  /** Show the full text in the common tooltip when it is cut off (default). A placeholder or a hint passes `false`. */
  tip?: boolean
}

/**
 * A line of text that ends with an ellipsis when it does not fit, and shows the whole text in the one common `Tooltip` only while it is cut off (a short text that fits gets no tip).
 * Whether it is cut is measured when the text or the width changes, so the answer is ready before a pointer arrives. Use it for the selected value of a dropdown and for any other single line that may be too long.
 */
export function TruncatedText({ children, className, tip = true }: TruncatedTextProps) {
  const holderRef = useRef<HTMLSpanElement>(null)
  const [cut, setCut] = useState(false)

  const measure = useCallback(() => {
    const text = holderRef.current?.querySelector<HTMLElement>('[data-truncated-text]')
    setCut(text ? text.scrollWidth > text.clientWidth : false)
  }, [])

  useEffect(() => {
    measure()
    const holder = holderRef.current
    if (!holder || typeof ResizeObserver === 'undefined') return undefined
    const observer = new ResizeObserver(measure)
    observer.observe(holder)
    return () => { observer.disconnect() }
  }, [children, measure])

  return (
    <span ref={holderRef} className="flex min-w-0 flex-1">
      <Tooltip content={tip && cut ? children : ''} triggerClassName="min-w-0 max-w-full flex-1">
        <span data-truncated-text className={cn('block min-w-0 flex-1 truncate', className)}>{children}</span>
      </Tooltip>
    </span>
  )
}
