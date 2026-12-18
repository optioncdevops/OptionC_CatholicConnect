import type { ReactNode } from 'react'

/**
 * A region that grows with its content up to a maximum height and then scrolls inside itself (a long saint biography, a long reading), so one long text never stretches the cards beside it. It is reachable by keyboard (it takes
 * focus, so the arrow keys scroll it) and named for assistive technology.
 */
export function ScrollPanel({ label, children }: { label: string; children?: ReactNode }) {
  return <div role="region" aria-label={label} tabIndex={0} className="max-h-[30rem] min-w-0 overflow-y-auto overscroll-contain [scrollbar-width:thin] [scrollbar-color:var(--color-fg-subtle)_transparent] rounded-md focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary-500">{children}</div>
}
