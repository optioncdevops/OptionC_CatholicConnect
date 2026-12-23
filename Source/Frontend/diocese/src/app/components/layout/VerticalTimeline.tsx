import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

export interface VerticalTimelineItem {
  key: string
  /** Id of the entry button (`btnTimelineEntry12`). */
  id?: string
  /** The date or period shown above the entry in the accent color ("12 Mar 2019 - Ongoing"). */
  dateLabel: string
  title: string
  /** The line under the title (a person, a place). */
  subtitle?: string
  /** A small status shown beside the date (a `Badge`). */
  badge?: ReactNode
}

export interface VerticalTimelineProps {
  /** Id of the timeline (`tlLeadership`). */
  id?: string
  /** Names the timeline for a screen reader ("Leadership Timeline"). */
  ariaLabel: string
  items: VerticalTimelineItem[]
  /** The key of the entry whose details are shown beside the timeline. */
  selectedKey?: string
  onSelect: (key: string) => void
}

/**
 * A chronological list on a vertical line (a history of appointments or assignments): each entry has a dot on the line, its date in the accent color, a title and a subtitle. The chosen entry is
 * highlighted; the page shows its details and picture beside the timeline. Meant for a short page of entries (the page pages the rest), so it never needs to scroll.
 */
export function VerticalTimeline({ id, ariaLabel, items, selectedKey, onSelect }: VerticalTimelineProps) {
  return (
    <ol id={id} aria-label={ariaLabel} className="relative flex flex-col gap-2 pl-6">
      <span className="absolute top-3 bottom-3 left-[0.6rem] w-0.5 rounded-full bg-line" aria-hidden />
      {items.map((item) => {
        const selected = item.key === selectedKey
        return (
          <li key={item.key} className="relative">
            <span className={cn('absolute top-4 -left-6 z-10 size-3.5 rounded-full border-2 bg-surface dark:bg-surface-raised', selected ? 'border-primary-600 bg-primary-600 ring-4 ring-primary-100 dark:border-primary-400 dark:bg-primary-400 dark:ring-primary-900' : 'border-primary-400')} aria-hidden />
            <button
              id={item.id}
              type="button"
              aria-current={selected ? 'true' : undefined}
              onClick={() => { onSelect(item.key) }}
              className={cn('flex w-full flex-col gap-0.5 rounded-lg border px-3 py-2 text-left transition-colors focus-visible:outline-2 focus-visible:outline-primary-500', selected ? 'border-primary-300 bg-primary-50 dark:border-primary-700 dark:bg-primary-950' : 'border-transparent hover:bg-surface-muted')}
            >
              <span className="flex flex-wrap items-center gap-2">
                <span className="text-sm font-semibold text-primary-700 dark:text-primary-300">{item.dateLabel}</span>
                {item.badge}
              </span>
              <span className="text-sm font-semibold text-fg">{item.title}</span>
              {item.subtitle ? <span className="text-xs text-fg-muted">{item.subtitle}</span> : null}
            </button>
          </li>
        )
      })}
    </ol>
  )
}
