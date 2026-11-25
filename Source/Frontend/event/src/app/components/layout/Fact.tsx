import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

export interface FactProps {
  /** Id of the value (`txtParishPatron`). */
  id?: string
  label: string
  /** The value; an empty one (`undefined`, `null`, `''`) shows `-`. */
  value?: ReactNode
  /** Keeps the line breaks of a text value (a reading, a note); the default folds them into the line. */
  multiline?: boolean
  /** A dense card (the calendar details): the label is bold and the value is a size smaller. */
  compact?: boolean
}

/** One label over its value in a read-only details card (a `Grid` of facts makes the card). */
export function Fact({ id, label, value, multiline, compact }: FactProps) {
  const empty = value === undefined || value === null || value === ''
  return (
    <div className="flex min-w-0 flex-col gap-0.5">
      <span className={cn('text-xs text-fg-muted', compact ? 'font-bold' : 'font-medium')}>{label}</span>
      <span id={id} className={cn(compact ? 'text-xs' : 'text-sm', 'break-words text-fg', multiline && 'whitespace-pre-line')}>{empty ? '-' : value}</span>
    </div>
  )
}
