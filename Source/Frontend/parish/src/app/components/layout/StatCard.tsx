import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { ChevronRight, TrendingDown, TrendingUp } from '@app/components/icons/fontAwesome'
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
  /** False hides the chevron of a linked card (the hover still shows it is a link). */
  chevron?: boolean
}

const TILE = {
  primary: 'bg-primary-50 text-primary-700 dark:bg-primary-950 dark:text-primary-300',
  info: 'bg-surface-muted text-primary-700 dark:text-primary-300',
  warning: 'bg-surface-muted text-warning-700 dark:text-warning-400',
  danger: 'bg-surface-muted text-danger-700 dark:text-danger-400',
} as const

/** One figure of a dashboard (the EventGive / Donor look, 2026-12-04: a quiet neutral icon tile, the figure in the interface font): icon tile, label, the figure (24 px, tabular) and an optional trend. With `to` the whole card is a link with a hover, a keyboard ring and a chevron. */
export function StatCard({ label, value, icon, trend, hint, to, id, muted, tone = 'primary', chevron = true }: StatCardProps) {
  const up = (trend ?? 0) >= 0
  const body = (
    <>
      {icon && <span className={cn('flex size-10 shrink-0 items-center justify-center rounded-lg', TILE[tone])}>{icon}</span>}
      <div className="min-w-0 flex-1">
        <p className="text-sm leading-5 font-medium text-fg-muted">{label}</p>
        <p className={cn('font-sans text-3xl leading-8 font-semibold tracking-tight whitespace-nowrap tabular-nums', muted ? 'text-fg-subtle' : 'text-fg')}>{value}</p>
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
      </div>
      {to && chevron && <ChevronRight className="hidden size-4 shrink-0 sm:block self-center text-fg-subtle transition-transform group-hover:translate-x-0.5 group-hover:text-primary-700 dark:group-hover:text-primary-300" aria-hidden />}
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
