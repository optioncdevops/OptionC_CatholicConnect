import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { cn } from '@app/utilities/cn'

export interface MetricItem {
  key: string
  /** Id of the link (`lnkStatMembers`) when the metric has a page. */
  id?: string
  label: string
  /** A small monochrome icon before the label. */
  icon?: ReactNode
  /** The figure as text, or null when the figure is not available (drawn as a dash and "Not available", never as zero). */
  display: string | null
  zero?: boolean
  to?: string
}

export interface MetricListProps {
  id?: string
  items: MetricItem[]
  /** Two columns at every width (a narrow card). */
  compact?: boolean
  /** One line under the group (the shared empty message). */
  note?: string
}

/** A group of metrics in one row (wrapping on a narrow screen) split by thin vertical rules: label with an optional icon on top, a 28 px figure below. */
export function MetricList({ id, items, compact, note }: MetricListProps) {
  return (
    <div>
      <ul id={id} className={cn('grid grid-cols-2 gap-y-3', !compact && 'sm:grid-cols-3 xl:grid-cols-[repeat(5,minmax(max-content,1fr))]')}>
        {items.map((item) => {
          const unavailable = item.display === null
          const body = (
            <>
              <span className="flex items-center gap-1.5 text-sm whitespace-nowrap text-fg-muted">
                {item.icon ? <span className="flex text-fg-subtle" aria-hidden>{item.icon}</span> : null}
                {item.label}
              </span>
              <span className={cn('mt-auto block pt-0.5 font-sans text-[1.75rem] leading-9 font-semibold tracking-tight tabular-nums', unavailable || item.zero ? 'text-fg-subtle' : 'text-fg')} aria-label={unavailable ? `${item.label}: not available` : undefined}>
                {item.display ?? '\u2013'}
              </span>
            </>
          )
          return (
            <li key={item.key} className={cn('flex flex-col border-l border-line pr-1 pl-4 first:border-l-0 first:pl-0', compact ? '[&:nth-child(2n+1)]:border-l-0 [&:nth-child(2n+1)]:pl-0' : 'max-sm:[&:nth-child(2n+1)]:border-l-0 max-sm:[&:nth-child(2n+1)]:pl-0 sm:max-xl:[&:nth-child(3n+1)]:border-l-0 sm:max-xl:[&:nth-child(3n+1)]:pl-0')}>
              {item.to ? <Link id={item.id} to={item.to} className="flex h-full flex-col rounded-sm hover:[&>span:last-child]:text-primary-700 dark:hover:[&>span:last-child]:text-primary-300">{body}</Link> : <div className="flex h-full flex-col">{body}</div>}
              {unavailable ? <span className="block text-[13px] text-fg-subtle italic">Not available</span> : null}
            </li>
          )
        })}
      </ul>
      {note ? <p className="mt-3.5 border-t border-line pt-3 text-sm text-fg-muted">{note}</p> : null}
    </div>
  )
}