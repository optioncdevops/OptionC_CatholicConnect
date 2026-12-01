import { useCallback, useEffect, useId, useRef, useState, type CSSProperties, type ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { cn } from '@app/utilities/cn'

export interface TooltipProps {
  text: string
  /** `group-right` shows the tip to the right of the whole row of controls (the nearest ancestor marked `data-tooltip-group`), so it never covers a neighbouring control. */
  side?: 'top' | 'bottom' | 'right' | 'group-right'
  children: ReactNode
  /** Extra classes for the wrapper, for a trigger that must fill its cell (a table header). */
  className?: string
}

const GAP = 8

/** Fixed position of the tooltip from the trigger rectangle, so no scrolling or clipping parent can cut it off. */
function place(rect: DOMRect, side: NonNullable<TooltipProps['side']>): CSSProperties {
  if (side === 'right' || side === 'group-right') return { left: rect.right + GAP, top: rect.top + rect.height / 2, transform: 'translateY(-50%)' }
  if (side === 'bottom') return { left: rect.left + rect.width / 2, top: rect.bottom + GAP, transform: 'translateX(-50%)' }
  return { left: rect.left + rect.width / 2, top: rect.top - GAP, transform: 'translate(-50%, -100%)' }
}

/**
 * Tooltip shown on hover and keyboard focus of the wrapped control, as a bold white label on a theme-coloured bubble with a small pointer towards the control. It is rendered in the body only while shown (so it is not in the accessibility tree otherwise),
 * is described to the control, stays open while the pointer is over it (WCAG 1.4.13) and Escape dismisses it.
 */
export function Tooltip({ text, side = 'top', children, className }: TooltipProps) {
  const tipId = useId()
  const anchorRef = useRef<HTMLSpanElement>(null)
  const timer = useRef<number | undefined>(undefined)
  const [style, setStyle] = useState<CSSProperties | null>(null)

  const show = useCallback(() => {
    window.clearTimeout(timer.current)
    const anchor = anchorRef.current
    if (anchor) setStyle(place((side === 'group-right' ? anchor.closest('[data-tooltip-group]') ?? anchor : anchor).getBoundingClientRect(), side))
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
    <span ref={anchorRef} className={cn('relative inline-flex', className)} aria-describedby={shown ? tipId : undefined} onMouseEnter={show} onMouseLeave={hideSoon} onFocus={show} onBlur={hide}>
      {children}
      {shown && createPortal(
        <span id={tipId} role="tooltip" style={style} onMouseEnter={show} onMouseLeave={hideSoon} className={cn('fixed z-[70] rounded-lg bg-primary-700 px-3 py-1.5 text-sm font-semibold whitespace-nowrap text-white shadow-pop dark:bg-primary-600')}>
          {text}
          <span aria-hidden className={cn('absolute size-2 rotate-45 bg-primary-700 dark:bg-primary-600', side === 'top' && '-bottom-1 left-1/2 -translate-x-1/2', side === 'bottom' && '-top-1 left-1/2 -translate-x-1/2', (side === 'right' || side === 'group-right') && 'top-1/2 -left-1 -translate-y-1/2')} />
        </span>,
        document.body,
      )}
    </span>
  )
}
