import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

export type BadgeTone = 'neutral' | 'primary' | 'success' | 'warning' | 'danger' | 'info' | 'gold'

const TONE: Record<BadgeTone, string> = {
  neutral: 'bg-surface-muted text-fg-muted ring-line',
  primary: 'bg-primary-50 text-primary-700 ring-primary-200 dark:bg-primary-950 dark:text-primary-200 dark:ring-primary-800',
  success: 'bg-success-50 text-success-700 ring-success-500/30 dark:bg-success-700/20 dark:text-success-400',
  warning: 'bg-warning-50 text-warning-700 ring-warning-500/30 dark:bg-warning-700/20 dark:text-warning-400',
  danger: 'bg-danger-50 text-danger-700 ring-danger-500/30 dark:bg-danger-700/20 dark:text-danger-400',
  info: 'bg-info-50 text-info-700 ring-info-500/30 dark:bg-info-700/20 dark:text-info-400',
  gold: 'bg-gold-400/15 text-gold-700 ring-gold-500/30 dark:text-gold-400',
}

export interface BadgeProps {
  tone?: BadgeTone
  dot?: boolean
  children: ReactNode
  className?: string
}

export function Badge({ tone = 'neutral', dot, children, className }: BadgeProps) {
  return (
    <span className={cn('inline-flex items-center gap-1.5 rounded-full px-2.5 py-0.5 text-xs font-medium ring-1 ring-inset', TONE[tone], className)}>
      {dot && <span className="size-1.5 rounded-full bg-current" aria-hidden />}
      {children}
    </span>
  )
}
