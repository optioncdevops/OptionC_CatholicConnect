import type { ReactNode } from 'react'
import { Inbox } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'

export interface EmptyStateProps {
  title: string
  description?: string
  icon?: ReactNode
  action?: ReactNode
  /** Less height, for an empty card of a dashboard or a tab (6 rows of padding less). */
  compact?: boolean
  className?: string
}

export function EmptyState({ title, description, icon, action, compact, className }: EmptyStateProps) {
  return (
    <div className={cn('flex flex-col items-center justify-center gap-2 px-6 text-center', compact ? 'py-5' : 'py-12', className)}>
      <span className={cn('flex items-center justify-center rounded-full bg-surface-muted text-fg-subtle', compact ? 'size-9' : 'size-12')}>{icon ?? <Inbox className="size-6" aria-hidden />}</span>
      <p className="text-sm font-semibold text-fg">{title}</p>
      {description && <p className="max-w-sm text-sm text-fg-muted">{description}</p>}
      {action && <div className="mt-2">{action}</div>}
    </div>
  )
}
