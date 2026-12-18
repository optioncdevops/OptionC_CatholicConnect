import type { ReactNode } from 'react'

/**
 * The footer of a card with one main action on the left and secondary actions (compact buttons) on the right; the secondary group wraps under the main action on a narrow card.
 * Without a main action the secondary group stays at the right.
 */
export function CardActions({ primary, secondary }: { primary?: ReactNode; secondary?: ReactNode }) {
  return (
    <div className="flex w-full flex-wrap items-center justify-between gap-x-4 gap-y-2">
      {primary}
      {secondary ? <div className="ml-auto flex flex-wrap items-center gap-2">{secondary}</div> : null}
    </div>
  )
}
