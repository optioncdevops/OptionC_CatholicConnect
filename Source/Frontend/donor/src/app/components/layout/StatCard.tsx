import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { ChevronRight, TrendingDown, TrendingUp } from 'lucide-react'
import { cn } from '@app/utilities/cn'

export interface StatCardProps {
  label: string
  value: string
  icon?: ReactNode
  /** Change versus the previous period, in percent. */
  trend?: number
  hint?: string
  /** Route of the module behind the figure; the card becomes a link to it. */
  to?: string
  /** Id of the link (`lnkStatParishes`); required with `to`. */
  id?: string
  /** The figure is zero or unknown: it is drawn in the quiet text colour so a real figure stands out. */
  muted?: boolean
  /** Colour of the icon tile. */
  tone?: 'primary' | 'info' | 'warning' | 'danger'
  /** More figures of the same card under the main one (`Overall` and its amount), each a label and its value on one line. */
  facts?: readonly StatFact[]
}

/** One more figure of a `StatCard`: a label and its formatted value. */
export interface StatFact {
  label: string
  value: string
}

const TILE = {
  primary: 'bg-primary-50 text-primary-700 dark:bg-primary-950 dark:text-primary-300',
  info: 'bg-info-50 text-info-700 dark:bg-info-700/20 dark:text-info-400',
  warning: 'bg-gold-400/20 text-gold-700 dark:bg-gold-500/20 dark:text-gold-400',
  danger: 'bg-danger-50 text-danger-700 dark:bg-danger-700/20 dark:text-danger-400',
} as const

/** One figure of a dashboard: icon tile, label, the figure (24 px, tabular) and an optional trend. With `to` the whole card is a link with a hover, a keyboard ring and a chevron. */
export function StatCard({ label, value, icon, trend, hint, to, id, muted, tone = 'primary', facts }: StatCardProps) {
  const up = (trend ?? 0) >= 0
  const body = (
    <>
      {icon && <span className={cn('flex size-10 shrink-0 items-center justify-center rounded-lg', TILE[tone])}>{icon}</span>}
      <div className="min-w-0 flex-1">
        <p className="text-sm leading-5 font-medium text-fg-muted">{label}</p>
        <p className={cn('font-heading text-3xl leading-8 font-semibold tracking-tight whitespace-nowrap tabular-nums', muted ? 'text-fg-subtle' : 'text-fg')}>{value}</p>
        {(trend !== undefined || hint) && (
          <div className="mt-0.5 flex items-center gap-2 text-xs">
            {trend !== undefined && (
              <span className={cn('inline-flex items-center gap-1 font-semibold', up ? 'text-success-700 dark:text-success-400' : 'text-danger-700 dark:text-danger-400')}>
                {up ? <TrendingUp className="size-3.5" aria-hidden /> : <TrendingDown className="size-3.5" aria-hidden />}
                {up ? '+' : '-'}{Math.abs(trend)}%
              </span>
            )}
            {hint && <span className="text-fg-subtle">{hint}</span>}
          </div>
        )}
        {facts && facts.length > 0 && (
          <dl className="mt-1 space-y-0.5 text-xs">
            {facts.map((fact) => (
              <div key={fact.label} className="flex gap-1.5">
                <dt className="text-fg-subtle">{fact.label}</dt>
                <dd className="font-semibold text-fg tabular-nums">{fact.value}</dd>
              </div>
            ))}
          </dl>
        )}
      </div>
      {to && <ChevronRight className="hidden size-4 shrink-0 sm:block self-center text-fg-subtle transition-transform group-hover:translate-x-0.5 group-hover:text-primary-700 dark:group-hover:text-primary-300" aria-hidden />}
    </>
  )
  const surface = 'group flex items-center gap-3 rounded-xl border border-line bg-surface px-4 py-3 shadow-card dark:bg-surface-raised'
  if (to) {
    return (
      <Link id={id} to={to} className={cn(surface, 'transition-colors hover:border-primary-200 hover:bg-primary-50/40 focus-visible:border-primary-500 dark:hover:bg-surface-muted')}>
        {body}
      </Link>
    )
  }
  return <div id={id} className={surface}>{body}</div>
}
