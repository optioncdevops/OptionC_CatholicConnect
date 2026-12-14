import { useEffect, useRef, type ReactNode } from 'react'

/**
 * The scrolling list of a chat: a fixed-height area that jumps to its last message whenever `scrollKey` changes (another conversation opened, a message
 * added), so the newest message is always in view, as in a messenger.
 */
export function ChatThread({ id, scrollKey, children }: { id?: string; scrollKey: unknown; children?: ReactNode }) {
  const box = useRef<HTMLDivElement>(null)
  useEffect(() => {
    const el = box.current
    if (el) el.scrollTop = el.scrollHeight
  }, [scrollKey])
  return (
    <div id={id} ref={box} className="flex max-h-[28rem] min-h-40 flex-col gap-3 overflow-y-auto pr-1">
      {children}
    </div>
  )
}
