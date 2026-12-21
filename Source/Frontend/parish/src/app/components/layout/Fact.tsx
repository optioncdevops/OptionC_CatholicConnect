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
}

/** One label over its value in a read-only details card (a `Grid` of facts makes the card): the label bold and the value regular, both at the same size (the Donor details look, 2026-12-04). */
export function Fact({ id, label, value, multiline }: FactProps) {
  const empty = value === undefined || value === null || value === ''
  return (
    <div className="flex min-w-0 flex-col gap-0.5">
      <span className="text-sm font-bold text-fg">{label}</span>
      <span id={id} className={cn('text-sm text-fg [overflow-wrap:anywhere]', multiline && 'whitespace-pre-line')}>{empty ? '-' : value}</span>
    </div>
  )
}
