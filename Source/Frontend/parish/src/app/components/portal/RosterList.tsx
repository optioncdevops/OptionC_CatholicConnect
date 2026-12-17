import type { ReactNode } from 'react'

/** One entry of a roster list. */
export interface RosterItem {
  id: string
  primary: string
  /** A muted line under the name. */
  secondary?: string
  /** A short figure at the end of the row (the member count). */
  meta?: string
  /** What stands before the name (an avatar, a quiet icon in a hairline tile). */
  leading?: ReactNode
}

/** A quiet roster for a short list of groups: the leading mark, the name (it folds) with a muted line, and a tabular figure at the end; rows are separated by whitespace only. */
export function RosterList({ id, items }: { id: string; items: readonly RosterItem[] }) {
  return (
    <ul id={id} className="flex flex-col gap-3">
      {items.map((item) => (
        <li key={item.id} id={`${id}${item.id}`} className="flex min-w-0 items-center gap-3">
          {item.leading}
          <div className="min-w-0 flex-1">
            <p className="text-[0.9375rem] leading-6 font-medium break-words text-fg">{item.primary}</p>
            {item.secondary ? <p className="text-[0.8125rem] leading-5 text-fg-muted">{item.secondary}</p> : null}
          </div>
          {item.meta ? <p className="shrink-0 text-sm font-medium text-fg-muted tabular-nums">{item.meta}</p> : null}
        </li>
      ))}
    </ul>
  )
}

/** A quiet outline icon in a 36 px hairline tile, the leading mark of a roster or feed entry that has no photo. */
export function QuietIconTile({ children }: { children?: ReactNode }) {
  return <span className="flex size-9 shrink-0 items-center justify-center rounded-lg border border-line bg-surface-muted/60 text-base text-fg-muted dark:bg-surface" aria-hidden>{children}</span>
}
