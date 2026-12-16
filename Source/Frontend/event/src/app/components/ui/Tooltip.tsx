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
  /** Extra classes of the bubble itself (`INFO_TIP_CLASS` for a contextual information tip: a narrower box that wraps). */
  bubbleClassName?: string
}

/** The look of a contextual information tip (the "i" beside a label, a section title, a switch or an option): compact, left-aligned, wrapping, regular weight. A short action label keeps the default bubble. */
export const INFO_TIP_CLASS = 'max-w-64 px-2.5 text-left text-xs font-normal whitespace-normal'

const GAP = 8
const EDGE = 4

type Side = NonNullable<TooltipProps['side']>
type ShownSide = 'top' | 'bottom' | 'right' | 'left'

/** Fixed position of the tooltip from the trigger rectangle, so no scrolling or clipping parent can cut it off. */
function place(rect: DOMRect, side: Side): CSSProperties {
  if (side === 'left') return { left: rect.left - GAP, top: rect.top + rect.height / 2, transform: 'translate(-100%, -50%)' }
  if (side === 'right' || side === 'group-right') return { left: rect.right + GAP, top: rect.top + rect.height / 2, transform: 'translateY(-50%)' }
  if (side === 'bottom') return { left: rect.left + rect.width / 2, top: rect.bottom + GAP, transform: 'translateX(-50%)' }
  return { left: rect.left + rect.width / 2, top: rect.top - GAP, transform: 'translate(-50%, -100%)' }
}

/**
 * Tooltip shown on hover and keyboard focus of the wrapped control, as a bold white label on a theme-coloured bubble with a small pointer towards the control. It is rendered in the body only while shown (so it is not in the accessibility tree otherwise),
 * is described to the control, stays open while the pointer is over it (WCAG 1.4.13) and Escape dismisses it.
 */
export function Tooltip({ text, side = 'top', children, className, bubbleClassName }: TooltipProps) {
  const tipId = useId()
  const anchorRef = useRef<HTMLSpanElement>(null)
  const timer = useRef<number | undefined>(undefined)
  const tipRef = useRef<HTMLSpanElement>(null)
  const [style, setStyle] = useState<CSSProperties | null>(null)
  const [rect, setRect] = useState<DOMRect | null>(null)
  const [resolved, setResolved] = useState<ShownSide>('top')

  const show = useCallback(() => {
    window.clearTimeout(timer.current)
    const anchor = anchorRef.current
    if (!anchor) return
    const r = (side === 'group-right' ? anchor.closest('[data-tooltip-group]') ?? anchor : anchor).getBoundingClientRect()
    setRect(r)
    setResolved(side === 'group-right' ? 'right' : side)
    setStyle(place(r, side))
  }, [side])
  // Focus moved by a script or left by a mouse click (a dialog focusing its Close button) is not a reason to show the tip; keyboard focus is.
  const showOnKeyboardFocus = useCallback((e: FocusEvent<HTMLSpanElement>) => {
    if (e.target.matches(':focus-visible')) show()
  }, [show])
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
    if (fits(resolved)) return
    const opposite: Record<ShownSide, ShownSide> = { top: 'bottom', bottom: 'top', left: 'right', right: 'left' }
    const next = [opposite[resolved], 'bottom' as const].find(fits)
    if (next) {
      setResolved(next)
      setStyle(place(rect, next))
    }
  }, [shown, rect, resolved])

  return (
    <span ref={anchorRef} className={cn('relative inline-flex', className)} aria-describedby={shown ? tipId : undefined} onMouseEnter={show} onMouseLeave={hideSoon} onFocus={showOnKeyboardFocus} onBlur={hide}>
      {children}
      {shown && createPortal(
        <span ref={tipRef} id={tipId} role="tooltip" style={style} onMouseEnter={show} onMouseLeave={hideSoon} className={cn('fixed z-[70] rounded-lg bg-primary-700 px-3 py-1.5 text-sm font-semibold whitespace-nowrap text-white shadow-pop dark:bg-primary-600', bubbleClassName)}>
          {text}
          <span aria-hidden className={cn('absolute size-2 rotate-45 bg-primary-700 dark:bg-primary-600', resolved === 'top' && '-bottom-1 left-1/2 -translate-x-1/2', resolved === 'bottom' && '-top-1 left-1/2 -translate-x-1/2', resolved === 'right' && 'top-1/2 -left-1 -translate-y-1/2', resolved === 'left' && 'top-1/2 -right-1 -translate-y-1/2')} />
        </span>,
        document.body,
      )}
    </span>
  )
}
