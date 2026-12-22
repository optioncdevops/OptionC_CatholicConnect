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
  /** A bold, larger label (the Event Details page and the public pages); the default is a small, muted label. */
  strongLabel?: boolean
}

/** One label over its value in a read-only details card (a `Grid` of facts makes the card). */
export function Fact({ id, label, value, multiline, compact, strongLabel }: FactProps) {
  const empty = value === undefined || value === null || value === ''
  return (
    <div className="flex min-w-0 flex-col gap-0.5">
      <span className={cn(strongLabel ? 'text-base font-bold text-fg' : cn('text-xs text-fg-muted', compact ? 'font-bold' : 'font-medium'))}>{label}</span>
      <span id={id} className={cn(compact ? 'text-xs' : 'text-sm', 'text-fg [overflow-wrap:anywhere]', multiline && 'whitespace-pre-line')}>{empty ? '-' : value}</span>
    </div>
  )
}
