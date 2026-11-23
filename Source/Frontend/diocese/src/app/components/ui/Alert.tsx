import type { ReactNode } from 'react'
import { AlertCircle, AlertTriangle, CheckCircle2, Info } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'

export type AlertTone = 'info' | 'success' | 'warning' | 'danger'

const TONE: Record<AlertTone, { box: string; icon: ReactNode }> = {
  info: { box: 'border-info-500/40 bg-info-50 text-info-700 dark:bg-info-700/15 dark:text-info-400', icon: <Info className="size-5" aria-hidden /> },
  success: { box: 'border-success-500/40 bg-success-50 text-success-700 dark:bg-success-700/15 dark:text-success-400', icon: <CheckCircle2 className="size-5" aria-hidden /> },
  warning: { box: 'border-warning-500/40 bg-warning-50 text-warning-700 dark:bg-warning-700/15 dark:text-warning-400', icon: <AlertTriangle className="size-5" aria-hidden /> },
  danger: { box: 'border-danger-500/40 bg-danger-50 text-danger-700 dark:bg-danger-700/15 dark:text-danger-400', icon: <AlertCircle className="size-5" aria-hidden /> },
}

export interface AlertProps {
  tone?: AlertTone
  title?: string
  children?: ReactNode
  className?: string
}

export function Alert({ tone = 'info', title, children, className }: AlertProps) {
  const { box, icon } = TONE[tone]
  return (
    <div role={tone === 'danger' ? 'alert' : 'status'} className={cn('flex gap-3 rounded-lg border p-4 text-sm', box, className)}>
      <span className="mt-0.5 shrink-0">{icon}</span>
      <div className="min-w-0 space-y-1">
        {title && <p className="font-semibold">{title}</p>}
        {children && <div className="whitespace-pre-line opacity-90">{children}</div>}
      </div>
    </div>
  )
}
