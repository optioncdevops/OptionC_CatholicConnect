import { useCallback, useEffect, useId, useRef, useState, type CSSProperties, type ReactNode, type FocusEvent } from 'react'
import { createPortal } from 'react-dom'
import { cn } from '@app/utilities/cn'

export interface TooltipProps {
  text: string
  side?: 'top' | 'bottom' | 'right'
  children: ReactNode
}

const GAP = 8

/** The hover delay before a tooltip opens, so moving the pointer across a row of buttons does not flash one under each. */
const HOVER_DELAY_MS = 250

/** The small arrow of the tooltip, pointing at the control on the side it opens from. */
const ARROW: Record<NonNullable<TooltipProps['side']>, string> = {
  top: 'left-1/2 -bottom-1 -translate-x-1/2',
  bottom: 'left-1/2 -top-1 -translate-x-1/2',
  right: 'top-1/2 -left-1 -translate-y-1/2',
}

/** The room a tooltip needs above its control (its height and the gap); with less, a `top` tooltip opens below instead, so one on a header button is not cut off by the top of the window. */
const ROOM_ABOVE = 40

/** The side the tooltip really opens on: `top` turns to `bottom` when the control is too close to the top of the window. */
function fitSide(rect: DOMRect, side: NonNullable<TooltipProps['side']>): NonNullable<TooltipProps['side']> {
  return side === 'top' && rect.top < ROOM_ABOVE ? 'bottom' : side
}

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
  const [openSide, setOpenSide] = useState<NonNullable<TooltipProps['side']>>(side)

  const show = useCallback(() => {
    window.clearTimeout(timer.current)
    if (anchorRef.current) {
      const rect = anchorRef.current.getBoundingClientRect()
      const fitted = fitSide(rect, side)
      setOpenSide(fitted)
      setStyle(place(rect, fitted))
    }
  }, [side])
  const hide = useCallback(() => {
    window.clearTimeout(timer.current)
    setStyle(null)
  }, [])
  /** Hover opens the tooltip after a short delay. */
  const showSoon = useCallback(() => {
    window.clearTimeout(timer.current)
    timer.current = window.setTimeout(show, HOVER_DELAY_MS)
  }, [show])
  /** Focus opens it only when the browser shows a focus ring (keyboard), not when a dialog moves the focus to its first button after a click. */
  const showOnFocus = useCallback((event: FocusEvent<HTMLSpanElement>) => {
    if (event.target instanceof Element && event.target.matches(':focus-visible')) show()
  }, [show])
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
    <span ref={anchorRef} className="relative inline-flex" aria-describedby={shown ? tipId : undefined} onMouseEnter={showSoon} onMouseLeave={hideSoon} onFocus={showOnFocus} onBlur={hide}>
      {children}
      {shown && createPortal(
        <span id={tipId} role="tooltip" style={style} onMouseEnter={show} onMouseLeave={hideSoon} className="fixed z-[70] animate-fade-in rounded-lg bg-fg px-2.5 py-1.5 text-xs leading-none font-medium whitespace-nowrap text-surface shadow-pop">
          {text}
          <span className={cn('absolute size-2 rotate-45 bg-fg', ARROW[openSide])} aria-hidden />
        </span>,
        document.body,
      )}
    </span>
  )
}
