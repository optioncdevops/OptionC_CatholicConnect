import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

export interface RowButtonProps {
  /** Id of the row (`btnOpenAIChat12`). */
  id?: string
  /** A small glyph before the label. */
  icon?: ReactNode
  label: string
  /** A short text at the end of the row (a date). */
  trailing?: string
  /** Let a long label run over several lines inside a rounded box instead of being cut to one line inside a pill. */
  wrap?: boolean
  disabled?: boolean
  onClick: () => void
}

/** A full-width row that is one button: a pill (or, with `wrap`, a rounded box) with an optional glyph, the label and a short text at the end. */
export function RowButton({ id, icon, label, trailing, wrap, disabled, onClick }: RowButtonProps) {
  return (
    <button
      id={id}
      type="button"
      disabled={disabled}
      onClick={onClick}
      className={cn(
        'flex w-full min-w-0 items-center gap-3 border border-line bg-surface px-4 py-2 text-left text-sm transition-colors hover:border-primary-300 hover:bg-primary-50/50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring/80 disabled:cursor-not-allowed disabled:opacity-50 dark:bg-surface-raised dark:hover:border-primary-700 dark:hover:bg-primary-950/40',
        wrap ? 'rounded-xl' : 'rounded-full',
      )}
    >
      {icon ? <span className="flex shrink-0 text-primary-600 dark:text-primary-300 [&>svg]:size-4" aria-hidden>{icon}</span> : null}
      <span className={cn('min-w-0 flex-1 font-medium text-fg', wrap ? '[overflow-wrap:anywhere]' : 'truncate')}>{label}</span>
      {trailing ? <span className="shrink-0 text-xs text-fg-subtle">{trailing}</span> : null}
    </button>
  )
}
