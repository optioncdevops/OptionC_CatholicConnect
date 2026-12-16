import type { ReactNode } from 'react'

export interface MediaRowProps {
  /** The fixed side (an avatar with a name), at the start. */
  lead: ReactNode
  /** The flexible side (title, text and action). */
  children: ReactNode
}

/** A horizontal card body: a fixed lead on the left (a person: avatar, name, designation) and the content filling the rest, set apart by a hairline; on a phone the lead stacks above the content. Grows with its content, never a fixed height. */
export function MediaRow({ lead, children }: MediaRowProps) {
  return (
    <div className="flex flex-col gap-4 sm:flex-row sm:items-start sm:gap-6">
      <div className="flex shrink-0 items-center gap-3 sm:w-56 sm:border-r sm:border-line sm:pr-6">{lead}</div>
      <div className="flex min-w-0 flex-1 flex-col gap-1.5">{children}</div>
    </div>
  )
}
