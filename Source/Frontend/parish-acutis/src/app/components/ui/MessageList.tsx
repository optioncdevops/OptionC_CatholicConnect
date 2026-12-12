import { useEffect, useRef, type ReactNode } from 'react'

export interface MessageListProps {
  /** Id of the list (`logAIChat`). */
  id?: string
  /** What the list is, read aloud by a screen reader ("Conversation"). */
  label: string
  /** Any value that changes when a message is added: the list then scrolls to the newest one. */
  scrollKey: unknown
  children?: ReactNode
}

/**
 * The scrolling list of the messages of a conversation (`role="log"`: a screen reader announces each new message politely). It scrolls to the bottom when `scrollKey`
 * changes (smoothly, unless the person asked for less motion) and can be scrolled with the keyboard. It has no frame of its own and takes the free height of its parent (a column with a fixed height, such as a `PinnedPanel`).
 */
export function MessageList({ id, label, scrollKey, children }: MessageListProps) {
  const ref = useRef<HTMLDivElement>(null)

  useEffect(() => {
    const element = ref.current
    if (!element) return
    const calm = window.matchMedia('(prefers-reduced-motion: reduce)').matches
    element.scrollTo({ top: element.scrollHeight, behavior: calm ? 'auto' : 'smooth' })
  }, [scrollKey])

  return (
    <div ref={ref} id={id} role="log" aria-live="polite" aria-label={label} tabIndex={0} className="flex min-h-0 flex-1 flex-col gap-4 overflow-y-auto p-1 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring">
      {children}
    </div>
  )
}
