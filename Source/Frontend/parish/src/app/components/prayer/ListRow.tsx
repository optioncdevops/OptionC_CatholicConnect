import type { ReactNode } from 'react'

export interface ListRowProps {
  id?: string
  title: string
  /** The muted line under the title. */
  meta?: string
  /** A badge or a button at the right. */
  aside?: ReactNode
}

/** One row of a plain list inside a card: a bold title with a muted line, a badge or button at the right, a hairline between rows. A long title or meta without spaces wraps inside the row, so the aside (the Play button) stays inside the card. */
export function ListRow({ id, title, meta, aside }: ListRowProps) {
  return (
    <li id={id} className="grid grid-cols-[minmax(0,1fr)_auto] items-center gap-x-2.5 gap-y-1 border-t border-line py-3 first:border-t-0 first:pt-0">
      <div className="min-w-0 [overflow-wrap:anywhere]">
        <b className="text-[0.9375rem] text-fg">{title}</b>
        {meta ? <div className="text-sm text-fg-muted">{meta}</div> : null}
      </div>
      {aside ? <span className="self-start">{aside}</span> : null}
    </li>
  )
}

/** The list that holds `ListRow`s. */
export function ListRows({ children }: { children?: ReactNode }) {
  return <ul>{children}</ul>
}
