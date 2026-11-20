import type { ReactNode } from 'react'
import { TrendingDown, TrendingUp } from 'lucide-react'
import { cn } from '@app/utilities/cn'

export interface StatCardProps {
  label: string
  value: string
  icon?: ReactNode
  /** Change versus the previous period, in percent. */
  trend?: number
  hint?: string
  /** Colour of the icon tile. */
  tone?: 'primary' | 'info' | 'warning' | 'danger'
}

const TILE = {
  primary: 'bg-primary-100 text-primary-600 dark:bg-primary-950 dark:text-primary-300',
  info: 'bg-info-50 text-info-600 dark:bg-info-700/20 dark:text-info-500',
  warning: 'bg-gold-400/20 text-gold-600 dark:bg-gold-500/20 dark:text-gold-400',
  danger: 'bg-danger-50 text-danger-600 dark:bg-danger-700/20 dark:text-danger-500',
} as const

export function StatCard({ label, value, icon, trend, hint, tone = 'primary' }: StatCardProps) {
  const up = (trend ?? 0) >= 0
  return (
    <div className="flex items-start gap-4 rounded-2xl border border-line bg-surface px-5 py-4 shadow-card dark:bg-surface-raised">
      {icon && <span className={cn('flex size-12 shrink-0 items-center justify-center rounded-xl', TILE[tone])}>{icon}</span>}
      <div className="min-w-0">
      <p className="text-sm font-medium text-fg-muted">{label}</p>
      <p className="mt-1 font-heading text-3xl font-extrabold tracking-tight text-fg">{value}</p>
      <div className="mt-1 flex items-center gap-2 text-xs">
        {trend !== undefined && (
          <span className={cn('inline-flex items-center gap-1 font-semibold', up ? 'text-success-600' : 'text-danger-600')}>
            {up ? <TrendingUp className="size-3.5" aria-hidden /> : <TrendingDown className="size-3.5" aria-hidden />}
            {up ? '+' : '-'}{Math.abs(trend)}%
          </span>
        )}
        {hint && <span className="text-fg-subtle">{hint}</span>}
      </div>
      </div>
    </div>
  )
}
