import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

export interface KpiCardProps {
  /** Id of the card (`crdDashboardParishes`). */
  id?: string
  label: string
  /** What the figure counts, as the hover text of the label; omit when the label is self-explanatory. */
  description?: string
  /** The figure as text (thousands separators already applied). */
  value: string
  /** The figure is zero: it is drawn quiet, without any extra emphasis. */
  zero?: boolean
  /** One outline icon, drawn in neutral grey on a neutral tile of the same size in every card. */
  icon: ReactNode
  /** The links and buttons at the bottom, always in the same places (View All left, Add right). */
  actions?: ReactNode
}

/**
 * One count of the diocese as its own card: the label above a large semibold figure on the left, one outline icon on a neutral tile on the right, and the actions along the
 * bottom behind a hairline. No colour belongs to a category. The card lifts its shadow and darkens its border on hover and shows a violet ring when a control inside it has
 * keyboard focus; nothing moves.
 */
export function KpiCard({ id, label, description, value, zero, icon, actions }: KpiCardProps) {
  return (
    <article
      id={id}
      className={cn(
        'flex min-w-0 flex-col rounded-xl border border-line-strong/60 bg-surface px-5 pt-4 pb-3 shadow-[0_1px_2px_rgb(16_24_40/0.05),0_6px_16px_-10px_rgb(16_24_40/0.10)] transition-[box-shadow,border-color] dark:border-line',
        'hover:border-line-strong hover:shadow-[0_1px_2px_rgb(16_24_40/0.06),0_10px_22px_-10px_rgb(16_24_40/0.16)] focus-within:ring-2 focus-within:ring-primary-500/40 motion-reduce:transition-none',
      )}
    >
      <div className="flex flex-1 items-center justify-between gap-3">
        <div className="min-w-0">
          <p className="text-[0.9375rem] leading-5 font-medium text-fg-muted" title={description}>{label}</p>
          <p className={cn('mt-0.5 font-sans text-[2.375rem] leading-[1.15] font-semibold tracking-tight tabular-nums', zero ? 'text-fg-subtle' : 'text-fg')}>{value}</p>
        </div>
        <span className="flex size-11 shrink-0 items-center justify-center rounded-lg bg-surface-muted text-xl text-fg-muted" aria-hidden>{icon}</span>
      </div>
      {actions ? <div className="mt-3 flex items-center justify-between gap-2 border-t border-line pt-2.5">{actions}</div> : null}
    </article>
  )
}