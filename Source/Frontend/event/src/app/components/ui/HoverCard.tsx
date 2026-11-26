import { useCallback, useEffect, useId, useLayoutEffect, useRef, useState, type CSSProperties, type ReactNode } from 'react'
import { createPortal } from 'react-dom'

export interface HoverCardProps {
  /** The card. It is drawn (and anything it loads is requested) only while it shows. */
  content: ReactNode
  /** Milliseconds the pointer rests on the trigger before the card opens (default 300); a keyboard focus opens it at once. */
  openDelay?: number
  children: ReactNode
}

/** Gap between the trigger and the card, and the least distance the card keeps from the edge of the window. */
const GAP = 8
const MARGIN = 8
const OPEN_DELAY_MS = 300
const CLOSE_DELAY_MS = 150

/**
 * A card with details that opens beside a trigger on hover and on keyboard focus (the calendar event preview): it sits centred under the trigger, above it when there is no room below, and stays
 * inside the window; it stays open while the pointer is over it, so a link or a button in it can be used, and Escape, a scroll or a resize closes it. The text of a short hint is a `Tooltip`; use this
 * for several lines, an image or data the card loads itself.
 */
export function HoverCard({ content, openDelay = OPEN_DELAY_MS, children }: HoverCardProps) {
  const cardId = useId()
  const anchorRef = useRef<HTMLSpanElement>(null)
  const cardRef = useRef<HTMLDivElement>(null)
  const timer = useRef<number | undefined>(undefined)
  const [open, setOpen] = useState(false)
  const [style, setStyle] = useState<CSSProperties>({ visibility: 'hidden' })

  const openSoon = useCallback(() => {
    window.clearTimeout(timer.current)
    timer.current = window.setTimeout(() => { setOpen(true) }, openDelay)
  }, [openDelay])
  const openNow = useCallback(() => {
    window.clearTimeout(timer.current)
    setOpen(true)
  }, [])
  const keepOpen = useCallback(() => { window.clearTimeout(timer.current) }, [])
  const close = useCallback(() => {
    window.clearTimeout(timer.current)
    setOpen(false)
    setStyle({ visibility: 'hidden' })
  }, [])
  const closeSoon = useCallback(() => {
    window.clearTimeout(timer.current)
    timer.current = window.setTimeout(close, CLOSE_DELAY_MS)
  }, [close])

  /** Places the card under the trigger (above it when it would leave the window), centred and kept inside the window; called again when the card changes size (its data arrived). */
  const place = useCallback(() => {
    const anchor = anchorRef.current?.getBoundingClientRect()
    const card = cardRef.current
    if (!anchor || !card) return
    const width = card.offsetWidth
    const height = card.offsetHeight
    const left = Math.min(Math.max(MARGIN, anchor.left + anchor.width / 2 - width / 2), Math.max(MARGIN, window.innerWidth - width - MARGIN))
    const below = anchor.bottom + GAP
    const above = anchor.top - GAP - height
    const top = below + height <= window.innerHeight - MARGIN ? below : above >= MARGIN ? above : Math.max(MARGIN, window.innerHeight - height - MARGIN)
    setStyle((current) => (current.left === left && current.top === top && current.visibility === 'visible' ? current : { left, top, visibility: 'visible' }))
  }, [])

  useLayoutEffect(() => {
    if (!open) return undefined
    place()
    const card = cardRef.current
    if (!card || typeof ResizeObserver === 'undefined') return undefined
    const observer = new ResizeObserver(place)
    observer.observe(card)
    return () => { observer.disconnect() }
  }, [open, place])

  useEffect(() => {
    if (!open) return undefined
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') close() }
    document.addEventListener('keydown', onKey)
    window.addEventListener('scroll', close, true)
    window.addEventListener('resize', close)
    return () => {
      document.removeEventListener('keydown', onKey)
      window.removeEventListener('scroll', close, true)
      window.removeEventListener('resize', close)
    }
  }, [open, close])
  useEffect(() => () => { window.clearTimeout(timer.current) }, [])

  return (
    <span ref={anchorRef} className="block min-w-0" aria-describedby={open ? cardId : undefined} onMouseEnter={openSoon} onMouseLeave={closeSoon} onFocus={openNow} onBlur={close}>
      {children}
      {open && createPortal(
        <div ref={cardRef} id={cardId} role="region" aria-label="Details" style={style} onMouseEnter={keepOpen} onMouseLeave={closeSoon} className="fixed z-[70] w-96 max-w-[90vw] overflow-hidden rounded-lg border border-line bg-surface p-4 text-left shadow-pop">
          {content}
        </div>,
        document.body,
      )}
    </span>
  )
}
