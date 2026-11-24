import type { ReactNode } from 'react'

export interface TicketStubProps {
  /** Id of the stub (`cardTicket12`). */
  id?: string
  /** The main part: what the ticket is. */
  children: ReactNode
  /** The part on the other side of the dashed tear line: a quantity and price, or a QR code. */
  aside?: ReactNode
}

/**
 * A card shaped like an admission ticket: a coloured edge, the main part, a dashed tear line and a smaller part on the far side (under the main part on a phone). Used
 * for the tickets on sale and for the passes of a booking, so the same object means the same thing in both places.
 */
export function TicketStub({ id, children, aside }: TicketStubProps) {
  return (
    <section id={id} className="flex min-w-0 flex-col overflow-hidden rounded-xl border border-line border-l-4 border-l-primary-600 bg-surface shadow-card sm:flex-row dark:bg-surface-raised dark:border-l-primary-300">
      <div className="min-w-0 flex-1 p-5">{children}</div>
      {aside && <div className="flex shrink-0 flex-col justify-center gap-2 border-t border-dashed border-line bg-surface-muted/60 p-5 sm:w-64 sm:border-l sm:border-t-0 dark:bg-surface">{aside}</div>}
    </section>
  )
}
