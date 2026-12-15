import type { ReactNode } from 'react'

/** A 48 px soft theme tile holding one icon, the same size as `DateTile`, for a list row that has no date. */
export function IconTile({ children }: { children?: ReactNode }) {
  return <span className="flex size-12 shrink-0 items-center justify-center rounded-xl bg-primary-50 text-primary-700 dark:bg-primary-500/15 dark:text-primary-200" aria-hidden>{children}</span>
}
