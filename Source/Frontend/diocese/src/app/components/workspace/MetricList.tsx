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
  /** `rule` (the default): one row split by thin vertical rules. `tiles`: each figure on its own soft rounded tile that fills the row (the dashboard cards). */
  variant?: 'rule' | 'tiles'
  /** A small title above a group of tiles (`tiles` only), for a card that holds more than one group. */
  heading?: string
}

/**
 * A group of metrics. By default one row (wrapping on a narrow screen) split by thin vertical rules: label with an optional icon on top, a 28 px figure below. With `variant="tiles"`
 * every figure is a soft rounded tile with its icon on a small chip; the tiles share the row equally, wrap on a narrow card and a tile with a page is a link that tints on hover.
 */
export function MetricList({ id, items, compact, note, variant = 'rule', heading }: MetricListProps) {
  if (variant === 'tiles') {
    return (
      <div>
        {heading ? <h3 className="mb-2 font-sans text-base leading-6 font-semibold! text-fg">{heading}</h3> : null}
        {items.length > 0 ? (
          <ul id={id} className="grid grid-cols-[repeat(auto-fit,minmax(10.5rem,1fr))] gap-3">
            {items.map((item) => {
              const unavailable = item.display === null
              const body = (
                <>
                  <span className="flex items-center gap-2 text-sm whitespace-nowrap text-fg-muted">
                    {item.icon ? <span className="flex size-7 shrink-0 items-center justify-center rounded-lg bg-primary-50 text-primary-600 dark:bg-primary-500/15 dark:text-primary-300" aria-hidden>{item.icon}</span> : null}
                    {item.label}
                  </span>
                  <span className={cn('mt-2 block font-sans text-[1.75rem] leading-9 font-semibold tracking-tight tabular-nums', unavailable || item.zero ? 'text-fg-subtle' : 'text-fg')} aria-label={unavailable ? `${item.label}: not available` : undefined}>
                    {item.display ?? '–'}
                  </span>
                  {unavailable ? <span className="block text-[13px] text-fg-subtle italic">Not available</span> : null}
                </>
              )
              return (
                <li key={item.key} className="flex">
                  {item.to
                    ? <Link id={item.id} to={item.to} className="flex w-full flex-col rounded-xl border border-line bg-surface-muted/60 px-4 py-3 transition-colors hover:border-primary-500/40 hover:bg-primary-50 motion-reduce:transition-none dark:hover:bg-primary-500/10 hover:[&>span:nth-of-type(2)]:text-primary-700 dark:hover:[&>span:nth-of-type(2)]:text-primary-300">{body}</Link>
                    : <div className="flex w-full flex-col rounded-xl border border-line bg-surface-muted/60 px-4 py-3">{body}</div>}
                </li>
              )
            })}
          </ul>
        ) : null}
        {note ? <p className="mt-3 text-sm text-fg-muted">{note}</p> : null}
      </div>
    )
  }
  return (
    <div>
      {items.length > 0 ? <ul id={id} className={cn('grid grid-cols-2 gap-y-4', !compact && 'sm:grid-cols-3 xl:grid-cols-[repeat(5,minmax(max-content,1fr))]')}>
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
            <li key={item.key} className={cn('flex flex-col border-l border-line pr-1 pl-4 first:border-l-0 first:pl-0', compact ? '[&:nth-child(2n+1)]:border-l-0 [&:nth-child(2n+1)]:pl-0' : 'max-sm:[&:nth-child(2n+1)]:border-l-0 max-sm:[&:nth-child(2n+1)]:pl-0 sm:max-xl:[&:nth-child(3n+1)]:border-l-0 sm:max-xl:[&:nth-child(3n+1)]:pl-0 xl:[&:nth-child(5n+1)]:border-l-0 xl:[&:nth-child(5n+1)]:pl-0')}>
              {item.to ? <Link id={item.id} to={item.to} className="flex h-full flex-col rounded-sm hover:[&>span:last-child]:text-primary-700 dark:hover:[&>span:last-child]:text-primary-300">{body}</Link> : <div className="flex h-full flex-col">{body}</div>}
              {unavailable ? <span className="block text-[13px] text-fg-subtle italic">Not available</span> : null}
            </li>
          )
        })}
      </ul> : null}
      {note ? <p className={cn('text-sm text-fg-muted', items.length > 0 && 'mt-4 border-t border-line pt-3')}>{note}</p> : null}
    </div>
  )
}