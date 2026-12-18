import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

export interface MetricCardProps {
  /** Id of the metric (`crdParish360Families`). */
  id?: string
  label: string
  /** The figure as text (thousands separators already applied). */
  value: string
  /** The figure is zero: drawn quiet. */
  zero?: boolean
  /** An outline icon on a soft theme tile, centred above the figure. */
  icon: ReactNode
  /** A muted line under the label (what the figure counts). */
  hint?: string
  /** The link at the bottom (View All); none when the menu does not show the page. */
  action?: ReactNode
}

/**
 * One figure of a bento card, centred: a soft theme icon tile (the same tile as the card headers), the figure large and tabular, the label, a muted caption and the View All link, all on one centre line inside a white tile with a hairline
 * border. A set of metrics reads as a row of balanced plaques, and the link is always visible, so it is clear the figure leads somewhere.
 */
export function MetricCard({ id, label, value, zero, icon, hint, action }: MetricCardProps) {
  return (
    <article id={id} className="flex min-w-0 flex-col items-center gap-0.5 rounded-xl border border-line bg-surface px-3 py-4 text-center dark:bg-surface-raised">
      <span className="mb-1.5 flex size-10 items-center justify-center rounded-xl bg-primary-50 text-lg text-primary-600 dark:bg-primary-500/15 dark:text-primary-300" aria-hidden>{icon}</span>
      <p className={cn('font-sans text-4xl leading-10 font-semibold tracking-tight tabular-nums', zero ? 'text-fg-subtle' : 'text-fg')}>{value}</p>
      <p className="text-sm font-medium text-fg">{label}</p>
      {hint ? <p className="text-[0.8125rem] text-fg-muted">{hint}</p> : null}
      {action ? <div className="mt-1.5 flex justify-center">{action}</div> : null}
    </article>
  )
}
