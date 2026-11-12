import type { ReactNode } from 'react'

export interface FactProps {
  /** Id of the value (`txtParishPatron`). */
  id?: string
  label: string
  /** The value; an empty one (`undefined`, `null`, `''`) shows `-`. */
  value?: ReactNode
}

/** One label over its value in a read-only details card (a `Grid` of facts makes the card). */
export function Fact({ id, label, value }: FactProps) {
  const empty = value === undefined || value === null || value === ''
  return (
    <div className="flex min-w-0 flex-col gap-0.5">
      <span className="text-xs font-medium text-fg-muted">{label}</span>
      <span id={id} className="text-sm break-words text-fg">{empty ? '-' : value}</span>
    </div>
  )
}
