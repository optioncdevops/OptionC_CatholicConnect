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
  /** The links and buttons at the bottom, always in the same places (View All left, Add right). Left out, the card has no action row and no hairline. */
  actions?: ReactNode
  /** A soft colour for the card (a light tinted background, border and icon tile); without it the card keeps the neutral surface. Give each card of a row the tone that matches what it counts. */
  tone?: KpiTone
}

export type KpiTone = 'primary' | 'secondary' | 'info' | 'success' | 'warning' | 'danger'

/** The light look of each tone: the card, its hairline above the actions and the icon tile. Every colour has a dark counterpart (the Event app's KPI cards). */
const TONE: Record<KpiTone, { card: string; divider: string; tile: string }> = {
  primary: { card: 'border-primary-500/25 bg-primary-50 hover:border-primary-500/50 dark:border-primary-500/25 dark:bg-primary-700/15', divider: 'border-primary-500/20', tile: 'bg-white/70 text-primary-700 dark:bg-surface/60 dark:text-primary-300' },
  secondary: { card: 'border-secondary-500/25 bg-secondary-50 hover:border-secondary-500/50 dark:border-secondary-500/25 dark:bg-secondary-700/15', divider: 'border-secondary-500/20', tile: 'bg-white/70 text-secondary-700 dark:bg-surface/60 dark:text-secondary-500' },
  info: { card: 'border-info-500/25 bg-info-50 hover:border-info-500/50 dark:border-info-500/25 dark:bg-info-700/15', divider: 'border-info-500/20', tile: 'bg-white/70 text-info-700 dark:bg-surface/60 dark:text-info-400' },
  success: { card: 'border-success-500/25 bg-success-50 hover:border-success-500/50 dark:border-success-500/25 dark:bg-success-700/15', divider: 'border-success-500/20', tile: 'bg-white/70 text-success-700 dark:bg-surface/60 dark:text-success-400' },
  warning: { card: 'border-warning-500/25 bg-warning-50 hover:border-warning-500/50 dark:border-warning-500/25 dark:bg-warning-700/15', divider: 'border-warning-500/20', tile: 'bg-white/70 text-warning-700 dark:bg-surface/60 dark:text-warning-400' },
  danger: { card: 'border-danger-500/25 bg-danger-50 hover:border-danger-500/50 dark:border-danger-500/25 dark:bg-danger-700/15', divider: 'border-danger-500/20', tile: 'bg-white/70 text-danger-700 dark:bg-surface/60 dark:text-danger-400' },
}

/**
 * One count as its own compact card (the look of the Event app, 2026-12-03): the label above a semibold figure on the left, one outline icon on a small tile on the right, and the actions
 * along the bottom behind a hairline (no row at all when there are no actions). With a `tone` the card, its hairline and its tile take a soft semantic colour. The card lifts its shadow
 * and darkens its border on hover and shows a ring when a control inside it has keyboard focus; nothing moves.
 */
export function KpiCard({ id, label, description, value, zero, icon, actions, tone }: KpiCardProps) {
  const look = tone ? TONE[tone] : undefined
  return (
    <article
      id={id}
      className={cn(
        'flex min-w-0 flex-col rounded-xl border px-4 pt-2.5 pb-2 shadow-[0_1px_2px_rgb(16_24_40/0.05),0_6px_16px_-10px_rgb(16_24_40/0.10)] transition-[box-shadow,border-color]',
        look ? look.card : 'border-line-strong/60 bg-surface dark:border-line hover:border-line-strong',
        'hover:shadow-[0_1px_2px_rgb(16_24_40/0.06),0_10px_22px_-10px_rgb(16_24_40/0.16)] focus-within:ring-2 focus-within:ring-primary-500/40 motion-reduce:transition-none',
      )}
    >
      <div className="flex flex-1 items-center justify-between gap-3">
        <div className="min-w-0">
          <p className="text-sm leading-5 font-medium text-fg-muted" title={description}>{label}</p>
          <p className={cn('font-sans text-[1.75rem] leading-[1.1] font-semibold tracking-tight tabular-nums', zero ? 'text-fg-subtle' : 'text-fg')}>{value}</p>
        </div>
        <span className={cn('flex size-9 shrink-0 items-center justify-center rounded-lg text-base', look ? look.tile : 'bg-surface-muted text-fg-muted')} aria-hidden>{icon}</span>
      </div>
      {actions ? <div className={cn('mt-2 flex items-center justify-between gap-2 border-t pt-2', look ? look.divider : 'border-line')}>{actions}</div> : null}
    </article>
  )
}