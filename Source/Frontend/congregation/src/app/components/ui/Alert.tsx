import type { ReactNode } from 'react'
import { AlertCircle, AlertTriangle, CheckCircle2, Info } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'

export type AlertTone = 'info' | 'success' | 'warning' | 'danger'

const TONE: Record<AlertTone, { box: string; icon: ReactNode }> = {
  info: { box: 'border-info-500/40 bg-info-50 text-info-700 dark:bg-info-700/15 dark:text-info-400', icon: <Info className="info-icon" aria-hidden /> },
  success: { box: 'border-success-500/40 bg-success-50 text-success-700 dark:bg-success-700/15 dark:text-success-400', icon: <CheckCircle2 className="size-5" aria-hidden /> },
  warning: { box: 'border-warning-500/40 bg-warning-50 text-warning-700 dark:bg-warning-700/15 dark:text-warning-400', icon: <AlertTriangle className="size-5" aria-hidden /> },
  danger: { box: 'border-danger-500/40 bg-danger-50 text-danger-700 dark:bg-danger-700/15 dark:text-danger-400', icon: <AlertCircle className="size-5" aria-hidden /> },
}

/** The solid accent bar at the left edge of an alert. */
const ACCENT: Record<AlertTone, string> = {
  info: 'border-l-info-600',
  success: 'border-l-success-600',
  warning: 'border-l-warning-600',
  danger: 'border-l-danger-600',
}

export interface AlertProps {
  /** Id of the note (`txtProposeParishNote`, rule F-20). */
  id?: string
  tone?: AlertTone
  title?: string
  children?: ReactNode
  className?: string
}

/**
 * A slim note (the look of the Event app, 2026-12-04): a small icon, the title and a text message flowing on one line (wrapping when long), a solid accent bar at the left edge and tight padding.
 * A message that is not plain text (a list, a link row) keeps its own block under the title.
 */
export function Alert({ id, tone = 'info', title, children, className }: AlertProps) {
  const { box, icon } = TONE[tone]
  const inline = typeof children === 'string' || typeof children === 'number'
  return (
    <div id={id} role={tone === 'danger' ? 'alert' : 'status'} className={cn('flex items-start gap-2 rounded-md border border-l-4 px-3 py-1.5 text-sm', box, ACCENT[tone], className)}>
      <span className="mt-0.5 flex size-4 shrink-0 items-center justify-center [&>svg:not(.info-icon)]:size-4">{icon}</span>
      <div className="min-w-0">
        {title && <span className="font-semibold">{title}{children && inline ? <span className="mx-1.5 opacity-60" aria-hidden>·</span> : null}</span>}
        {children && (inline ? <span className="whitespace-pre-line opacity-90">{children}</span> : <div className={cn('whitespace-pre-line opacity-90', title && 'mt-0.5')}>{children}</div>)}
      </div>
    </div>
  )
}
