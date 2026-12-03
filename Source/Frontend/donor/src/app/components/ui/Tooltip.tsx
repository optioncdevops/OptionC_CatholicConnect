import { useCallback, useEffect, useId, useLayoutEffect, useRef, useState, type CSSProperties, type FocusEvent, type ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { cn } from '@app/utilities/cn'

export interface TooltipProps {
  text: string
  /** `group-right` shows the tip to the right of the whole row of controls (the nearest ancestor marked `data-tooltip-group`), so it never covers a neighbouring control. */
  side?: 'top' | 'bottom' | 'right' | 'left' | 'group-right'
  children: ReactNode
  /** Extra classes for the wrapper, for a trigger that must fill its cell (a table header). */
  className?: string
}

const GAP = 8
const EDGE = 4

/** The hover delay before a tooltip opens, so moving the pointer across a row of buttons does not flash one under each. */
const HOVER_DELAY_MS = 250

type Side = NonNullable<TooltipProps['side']>
type ShownSide = 'top' | 'bottom' | 'right' | 'left'

/** The small arrow of the tooltip, pointing at the control on the side it opens from. */
const ARROW: Record<ShownSide, string> = {
  top: 'left-1/2 -bottom-1 -translate-x-1/2',
  bottom: 'left-1/2 -top-1 -translate-x-1/2',
  right: 'top-1/2 -left-1 -translate-y-1/2',
  left: 'top-1/2 -right-1 -translate-y-1/2',
}

/** The room a tooltip needs above its control (its height and the gap); with less, a `top` tooltip opens below instead, so one on a header button is not cut off by the top of the window. */
const ROOM_ABOVE = 40

/** Fixed position of the tooltip from the trigger rectangle, so no scrolling or clipping parent can cut it off. */
function place(rect: DOMRect, side: ShownSide): CSSProperties {
  if (side === 'left') return { left: rect.left - GAP, top: rect.top + rect.height / 2, transform: 'translate(-100%, -50%)' }
  if (side === 'right') return { left: rect.right + GAP, top: rect.top + rect.height / 2, transform: 'translateY(-50%)' }
  if (side === 'bottom') return { left: rect.left + rect.width / 2, top: rect.bottom + GAP, transform: 'translateX(-50%)' }
  return { left: rect.left + rect.width / 2, top: rect.top - GAP, transform: 'translate(-50%, -100%)' }
}

/** The side asked for, as drawn: `group-right` is `right` of the group, and `top` turns to `bottom` when the control is too close to the top of the window. */
function firstSide(rect: DOMRect, side: Side): ShownSide {
  if (side === 'group-right') return 'right'
  return side === 'top' && rect.top < ROOM_ABOVE ? 'bottom' : side
}

/**
 * Tooltip shown on hover and keyboard focus of the wrapped control, as a bold white label on a theme-coloured bubble with a small pointer towards the control (the look of the Event app). It is rendered in the body only while shown (so it is not in the accessibility tree otherwise),
 * is described to the control, stays open while the pointer is over it (WCAG 1.4.13), flips to the other side when it would leave the window, and Escape dismisses it.
 */
export function Tooltip({ text, side = 'top', children, className }: TooltipProps) {
  const tipId = useId()
  const anchorRef = useRef<HTMLSpanElement>(null)
  const tipRef = useRef<HTMLSpanElement>(null)
  const timer = useRef<number | undefined>(undefined)
  const [style, setStyle] = useState<CSSProperties | null>(null)
  const [rect, setRect] = useState<DOMRect | null>(null)
  const [openSide, setOpenSide] = useState<ShownSide>('top')

  const show = useCallback(() => {
    window.clearTimeout(timer.current)
    const anchor = anchorRef.current
    if (!anchor) return
    const r = (side === 'group-right' ? anchor.closest('[data-tooltip-group]') ?? anchor : anchor).getBoundingClientRect()
    const fitted = firstSide(r, side)
    setRect(r)
    setOpenSide(fitted)
    setStyle(place(r, fitted))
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

  // A tip that would leave the window flips to the opposite side, then to the bottom, so it is never cut off.
  useLayoutEffect(() => {
    const tip = tipRef.current
    if (!shown || !tip || !rect) return
    const box = tip.getBoundingClientRect()
    const fits = (s: ShownSide): boolean => {
      const at = place(rect, s)
      const left = (at.left as number) - (s === 'left' ? box.width : s === 'right' ? 0 : box.width / 2)
      const top = (at.top as number) - (s === 'top' ? box.height : s === 'bottom' ? 0 : box.height / 2)
      return left >= EDGE && top >= EDGE && left + box.width <= window.innerWidth - EDGE && top + box.height <= window.innerHeight - EDGE
    }
    if (fits(openSide)) return
    const opposite: Record<ShownSide, ShownSide> = { top: 'bottom', bottom: 'top', left: 'right', right: 'left' }
    const next = [opposite[openSide], 'bottom' as const].find(fits)
    if (next) {
      setOpenSide(next)
      setStyle(place(rect, next))
    }
  }, [shown, rect, openSide])

  return (
    <span ref={anchorRef} className={cn('relative inline-flex', className)} aria-describedby={shown ? tipId : undefined} onMouseEnter={showSoon} onMouseLeave={hideSoon} onFocus={showOnFocus} onBlur={hide}>
      {children}
      {shown && createPortal(
        <span ref={tipRef} id={tipId} role="tooltip" style={style} onMouseEnter={show} onMouseLeave={hideSoon} className="fixed z-[70] animate-fade-in rounded-lg bg-primary-700 px-3 py-1.5 text-sm font-semibold whitespace-nowrap text-white shadow-pop dark:bg-primary-600">
          {text}
          <span className={cn('absolute size-2 rotate-45 bg-primary-700 dark:bg-primary-600', ARROW[openSide])} aria-hidden />
        </span>,
        document.body,
      )}
    </span>
  )
}
