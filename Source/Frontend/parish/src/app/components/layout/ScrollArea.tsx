import type { ReactNode } from 'react'

/** The fixed heights of a scroll area: `sm` 14 rem, `md` 20 rem, `lg` 28 rem; `fill` takes the height of the flex column it sits in (from a small screen up, 14 rem on a phone). */
const HEIGHT = { sm: 'max-h-56', md: 'max-h-80', lg: 'max-h-[28rem]', fill: 'max-h-56 sm:absolute sm:inset-0 sm:max-h-none' }

export interface ScrollAreaProps {
  id?: string
  /** Names the area for a screen reader (Title Case). */
  label: string
  /** The tallest the area grows before it scrolls inside itself; `fill` is the height of its column (for a column beside a taller one, so both end level). */
  height?: keyof typeof HEIGHT
  children?: ReactNode
}

/** A block that keeps a fixed maximum height: content that is taller scrolls inside the block (keyboard reachable) instead of stretching the page. */
export function ScrollArea({ id, label, height = 'md', children }: ScrollAreaProps) {
  const area = <div id={id} role="region" aria-label={label} tabIndex={0} className={`${HEIGHT[height]} min-w-0 overflow-y-auto pr-1 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring`}>{children}</div>
  return height === 'fill' ? <div className="relative min-w-0 sm:min-h-0 sm:flex-1">{area}</div> : area
}
