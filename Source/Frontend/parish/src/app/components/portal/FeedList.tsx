import type { ReactNode } from 'react'

/** A compact calendar square: the month in small muted capitals over the day in a larger figure, inside a neutral hairline tile. */
export function DateSquare({ month, day }: { month: string; day: string }) {
  return (
    <span className="flex size-12 shrink-0 flex-col items-center justify-center rounded-xl border border-line bg-surface text-fg dark:bg-surface-raised" aria-hidden>
      <span className="text-[0.625rem] leading-3 font-semibold tracking-wider text-fg-muted uppercase">{month}</span>
      <span className="font-sans text-lg leading-6 font-semibold tabular-nums">{day}</span>
    </span>
  )
}

/** One entry of a feed list. */
export interface FeedItem {
  id: string
  title: string
  /** A muted line under the title (the date or the dates). */
  meta?: string
  /** What stands before the entry (a `DateSquare`, an icon tile). */
  leading?: ReactNode
}

/**
 * A communication feed: each entry is its leading mark (a date square), the title in a semibold line that folds and never truncates, and a muted line under it, one under the other with a light hairline between them. Nothing reacts, because the entries
 * are not links (View All opens the page).
 */
export function FeedList({ id, items }: { id: string; items: readonly FeedItem[] }) {
  return (
    <ul id={id} className="flex flex-col divide-y divide-line/70">
      {items.map((item) => (
        <li key={item.id} id={`${id}${item.id}`} className="flex min-w-0 items-center gap-4 py-3 first:pt-0 last:pb-0">
          {item.leading}
          <div className="min-w-0">
            <p className="text-[0.9375rem] leading-6 font-semibold break-words text-fg">{item.title}</p>
            {item.meta ? <p className="text-[0.8125rem] leading-5 text-fg-muted">{item.meta}</p> : null}
          </div>
        </li>
      ))}
    </ul>
  )
}
