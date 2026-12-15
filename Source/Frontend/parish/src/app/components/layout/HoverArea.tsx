import type { FocusEvent, ReactNode } from 'react'

export interface HoverAreaProps {
  id?: string
  /** Called with true when the pointer enters the area or focus moves into it, and with false when both have left (for something that must wait while the person is using the area, such as a rotating card). */
  onHoverChange: (hovering: boolean) => void
  children?: ReactNode
}

/** A wrapper that reports whether the pointer or the keyboard focus is inside it. It draws nothing of its own. */
export function HoverArea({ id, onHoverChange, children }: HoverAreaProps) {
  const leaveFocus = (event: FocusEvent<HTMLDivElement>) => {
    if (!event.currentTarget.contains(event.relatedTarget)) onHoverChange(false)
  }
  return (
    <div id={id} className="min-w-0" onMouseEnter={() => { onHoverChange(true) }} onMouseLeave={() => { onHoverChange(false) }} onFocus={() => { onHoverChange(true) }} onBlur={leaveFocus}>
      {children}
    </div>
  )
}
