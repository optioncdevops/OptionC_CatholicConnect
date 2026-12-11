import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

export interface PillButtonProps {
  id?: string
  /** On or off: a chosen filter or a prayer already offered. */
  pressed?: boolean
  /** `filter` (default) is a quiet chip; `action` is an outlined brand-colour button that fills when pressed. */
  kind?: 'filter' | 'action'
  disabled?: boolean
  icon?: ReactNode
  onClick: () => void
  children?: ReactNode
}

/** A rounded toggle button: the category chips of the prayer wall and video list, and the I Prayed button of a wall card. */
export function PillButton({ id, pressed = false, kind = 'filter', disabled, icon, onClick, children }: PillButtonProps) {
  return (
    <button
      id={id}
      type="button"
      aria-pressed={pressed}
      disabled={disabled}
      onClick={onClick}
      className={cn(
        'inline-flex min-h-[2.125rem] items-center gap-1.5 rounded-full border px-3 text-sm font-semibold transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring disabled:cursor-not-allowed disabled:opacity-50 [&>svg]:size-[0.9375rem]',
        kind === 'filter' && (pressed ? 'border-primary-300 bg-primary-50 text-primary-700 dark:border-primary-600 dark:bg-primary-500/15 dark:text-primary-300' : 'border-line bg-surface text-fg-muted hover:text-fg dark:bg-surface-raised'),
        kind === 'action' && (pressed ? 'border-primary-600 bg-primary-600 text-white dark:border-primary-400 dark:bg-primary-400 dark:text-primary-950' : 'border-primary-300 bg-surface text-primary-700 hover:bg-primary-50 dark:border-primary-600 dark:bg-surface-raised dark:text-primary-300'),
      )}
    >
      {icon}
      {children}
    </button>
  )
}

/** A wrapping row of `PillButton`s. */
export function PillGroup({ children }: { children?: ReactNode }) {
  return <div className="flex flex-wrap gap-1.5">{children}</div>
}
