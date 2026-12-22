import { cloneElement, isValidElement, useCallback, useEffect, useId, useRef, useState, type CSSProperties, type ReactElement, type ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { cn } from '@app/utilities/cn'

export type TooltipSide = 'top' | 'bottom' | 'left' | 'right'

export interface TooltipProps {
  /** What the tip says: a short text, or a small element. A tip is a label or a hint, never the only way to reach information. Empty content shows no tip. */
  content: ReactNode
  /** Where it opens; it flips to the opposite side when there is no room. Default `top`. */
  side?: TooltipSide
  /** Milliseconds a pointer rests on the trigger before the tip opens (default 300). Keyboard focus opens it at once. */
  delay?: number
  /** Classes of the tip bubble (a wider box: `max-w-64`). */
  className?: string
  /** Let the wrapper fill the free width of a flex row and shrink below its content, so a trigger that holds truncated text can show its "...". */
  fill?: boolean
  /** Classes of the wrapper around the trigger. */
  triggerClassName?: string
  /** The element the tip describes. A focusable control (a button, a link) so the keyboard reaches the tip. */
  children: ReactNode
}

/** The look of a contextual information tip (the "i" beside a label, a section title, a switch or an option): compact, left-aligned, wrapping, regular weight. A short action label keeps the default bubble. */
export const INFO_TIP_CLASS = 'max-w-64 px-2.5 text-left text-xs font-normal whitespace-normal'

const GAP = 8
const ARROW = 5

interface Placement {
  style: CSSProperties
  arrow: CSSProperties
  side: TooltipSide
}

const OPPOSITE: Record<TooltipSide, TooltipSide> = { top: 'bottom', bottom: 'top', left: 'right', right: 'left' }

/** Fixed position of the tip and of its arrow from the trigger rectangle, flipped to the other side when the first has no room: no clipping parent can cut it off. */
function place(rect: DOMRect, wanted: TooltipSide, tip: HTMLElement | null): Placement {
  // The bubble is not measured yet: keep it off screen for this first pass, so a tall one never opens over the pointer (that would end the hover) before its real size is known.
  if (!tip) return { side: wanted, style: { left: -9999, top: -9999 }, arrow: {} }
  const width = tip?.offsetWidth ?? 160
  const height = tip?.offsetHeight ?? 28
  const room: Record<TooltipSide, number> = { top: rect.top, bottom: window.innerHeight - rect.bottom, left: rect.left, right: window.innerWidth - rect.right }
  const needed = wanted === 'top' || wanted === 'bottom' ? height + GAP + ARROW : width + GAP + ARROW
  const side = room[wanted] >= needed || room[OPPOSITE[wanted]] < needed ? wanted : OPPOSITE[wanted]
  const cx = rect.left + rect.width / 2
  const cy = rect.top + rect.height / 2
  // The tip is kept inside the window; the arrow keeps pointing at the trigger.
  const left = Math.max(8, Math.min(cx - width / 2, window.innerWidth - width - 8))
  const top = Math.max(8, Math.min(cy - height / 2, window.innerHeight - height - 8))
  if (side === 'top') return { side, style: { left, top: rect.top - GAP - height }, arrow: { left: cx - left - ARROW, bottom: -ARROW + 1 } }
  if (side === 'bottom') return { side, style: { left, top: rect.bottom + GAP }, arrow: { left: cx - left - ARROW, top: -ARROW + 1 } }
  if (side === 'left') return { side, style: { left: rect.left - GAP - width, top }, arrow: { top: cy - top - ARROW, right: -ARROW + 1 } }
  return { side, style: { left: rect.right + GAP, top }, arrow: { top: cy - top - ARROW, left: -ARROW + 1 } }
}

/**
 * The one tooltip of the application. It opens when a pointer rests on the trigger (after `delay`) or the trigger gets keyboard focus, closes on leaving, on blur and on Escape,
 * stays open while the pointer is over it (WCAG 1.4.13), never opens on a focus that came from a mouse click or from code (only keyboard focus does), closes when the trigger is pressed, flips when there is no room, and is described to the control (`aria-describedby`). It is drawn in the body, so no
 * clipping parent cuts it off, and only while shown (it is not in the accessibility tree otherwise). Use it for icon-only controls, short hints and truncated text.
 */
export function Tooltip({ content, side = 'top', delay = 300, className, fill, triggerClassName, children }: TooltipProps) {
  const tipId = useId()
  const anchorRef = useRef<HTMLSpanElement>(null)
  const tipRef = useRef<HTMLSpanElement>(null)
  const timer = useRef<number | undefined>(undefined)
  const [placement, setPlacement] = useState<Placement | null>(null)

  const locate = useCallback(() => {
    if (anchorRef.current) setPlacement(place(anchorRef.current.getBoundingClientRect(), side, tipRef.current))
  }, [side])
  const showSoon = useCallback(() => {
    window.clearTimeout(timer.current)
    timer.current = window.setTimeout(locate, delay)
  }, [delay, locate])
  const showNow = useCallback(() => {
    window.clearTimeout(timer.current)
    locate()
  }, [locate])
  const hide = useCallback(() => {
    window.clearTimeout(timer.current)
    setPlacement(null)
  }, [])
  const hideSoon = useCallback(() => {
    window.clearTimeout(timer.current)
    timer.current = window.setTimeout(() => { setPlacement(null) }, 350)
  }, [])

  const shown = placement !== null
  useEffect(() => {
    if (!shown) return
    // Measured once it is in the page: the real size gives the right side and position.
    locate()
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') hide() }
    document.addEventListener('keydown', onKey)
    // A scroll anywhere (a text area, a menu list) fires this too: the tip closes only when the trigger itself has moved.
    const start = anchorRef.current?.getBoundingClientRect()
    const onScroll = () => {
      const now = anchorRef.current?.getBoundingClientRect()
      if (!start || !now || Math.abs(now.top - start.top) > 1 || Math.abs(now.left - start.left) > 1) hide()
    }
    window.addEventListener('scroll', onScroll, true)
    window.addEventListener('resize', hide)
    return () => {
      document.removeEventListener('keydown', onKey)
      window.removeEventListener('scroll', onScroll, true)
      window.removeEventListener('resize', hide)
    }
  }, [shown, locate, hide])
  useEffect(() => () => { window.clearTimeout(timer.current) }, [])

  const empty = content === null || content === undefined || content === false || content === ''
  if (empty) return <>{children}</>
  const described = isValidElement(children) ? cloneElement(children as ReactElement<{ 'aria-describedby'?: string }>, { 'aria-describedby': shown ? tipId : undefined }) : children

  return (
    <span ref={anchorRef} className={cn('relative inline-flex', fill && 'min-w-0 flex-1', triggerClassName)} onMouseEnter={showSoon} onMouseLeave={hideSoon} onFocus={(e) => { if (e.target.matches(':focus-visible')) showNow() }} onBlur={hide} onClick={hide}>
      {described}
      {shown && createPortal(
        <span ref={tipRef} id={tipId} role="tooltip" style={placement.style} onMouseEnter={showNow} onMouseLeave={hideSoon} className={cn('fixed z-[70] max-w-72 animate-fade-in rounded-lg bg-primary-700 px-3 py-1.5 text-sm leading-snug font-semibold text-white shadow-pop dark:bg-primary-600', className)}>
          {content}
          <span aria-hidden style={placement.arrow} className="absolute size-2.5 rotate-45 bg-primary-700 dark:bg-primary-600" />
        </span>,
        document.body,
      )}
    </span>
  )
}
