import type { ReactNode } from 'react'

/** The grid of `HourButton`s: as many columns of at least 110 px as fit the width. */
export function HourGrid({ children }: { children?: ReactNode }) {
  return <div className="grid grid-cols-[repeat(auto-fill,minmax(6.875rem,1fr))] gap-2">{children}</div>
}
