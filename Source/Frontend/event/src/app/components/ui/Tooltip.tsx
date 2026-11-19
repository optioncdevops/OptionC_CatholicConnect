import { useCallback, useEffect, useId, useRef, useState, type CSSProperties, type ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { cn } from '@app/utilities/cn'

export interface TooltipProps {
  text: string
  side?: 'top' | 'bottom' | 'right'
  children: ReactNode
}

const GAP = 8

/** Fixed position of the tooltip from the trigger rectangle, so no scrolling or clipping parent can cut it off. */
function place(rect: DOMRect, side: NonNullable<TooltipProps['side']>): CSSProperties {
  if (side === 'right') return { left: rect.right + GAP, top: rect.top + rect.height / 2, transform: 'translateY(-50%)' }
  if (side === 'bottom') return { left: rect.left + rect.width / 2, top: rect.bottom + GAP, transform: 'translateX(-50%)' }
  return { left: rect.left + rect.width / 2, top: rect.top - GAP, transform: 'translate(-50%, -100%)' }
}

/**
 * Tooltip shown on hover and keyboard focus of the wrapped control. It is rendered in the body only while shown (so it is not in the accessibility tree otherwise),
 * is described to the control, stays open while the pointer is over it (WCAG 1.4.13) and Escape dismisses it.
 */
export function Tooltip({ text, side = 'top', children }: TooltipProps) {
  const tipId = useId()
  const anchorRef = useRef<HTMLSpanElement>(null)
  const timer = useRef<number | undefined>(undefined)
  const [style, setStyle] = useState<CSSProperties | null>(null)

  const show = useCallback(() => {
    window.clearTimeout(timer.current)
    if (anchorRef.current) setStyle(place(anchorRef.current.getBoundingClientRect(), side))
  }, [side])
  const hide = useCallback(() => {
    window.clearTimeout(timer.current)
    setStyle(null)
  }, [])
  const hideSoon = useCallback(() => {
    window.clearTimeout(timer.current)
    timer.current = window.setTimeout(() => { setStyle(null) }, 120)
  }, [])

  const shown = style !== null
  useEffect(() => {
    if (!shown) return
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') hide() }
    document.addEventListener('keydown', onKey)
    window.addEventListener('scroll', hide, true)
    window.addEventListener('resize', hide)
    return () => {
      document.removeEventListener('keydown', onKey)
      window.removeEventListener('scroll', hide, true)
      window.removeEventListener('resize', hide)
    }
  }, [shown, hide])
  useEffect(() => () => { window.clearTimeout(timer.current) }, [])

  return (
    <span ref={anchorRef} className="relative inline-flex" aria-describedby={shown ? tipId : undefined} onMouseEnter={show} onMouseLeave={hideSoon} onFocus={show} onBlur={hide}>
      {children}
      {shown && createPortal(
        <span id={tipId} role="tooltip" style={style} onMouseEnter={show} onMouseLeave={hideSoon} className={cn('fixed z-[70] rounded-md bg-fg px-2 py-1 text-xs whitespace-nowrap text-surface shadow-pop')}>
          {text}
        </span>,
        document.body,
      )}
    </span>
  )
}
