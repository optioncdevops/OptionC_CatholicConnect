import type { ReactNode } from 'react'

export interface ReadingRowProps {
  id?: string
  /** The kind of reading (`First Reading`). */
  label: string
  /** The reference in bold (`Genesis 3:9-15, 20`). */
  reference: string
  /** The muted line under it. */
  summary?: ReactNode
}

/** One reading of the Mass: its kind on the left, its reference and a one-line summary on the right, a hairline between rows. */
export function ReadingRow({ id, label, reference, summary }: ReadingRowProps) {
  return (
    <div id={id} className="grid gap-x-4 gap-y-1 border-t border-line py-3 first:border-t-0 first:pt-1 sm:grid-cols-[9.375rem_minmax(0,1fr)]">
      <dt className="font-semibold text-fg">{label}</dt>
      <dd className="m-0 text-fg-muted">
        <b className="text-fg">{reference}</b>
        {summary ? <><br />{summary}</> : null}
      </dd>
    </div>
  )
}

/** The list that holds `ReadingRow`s. */
export function ReadingRows({ children }: { children?: ReactNode }) {
  return <dl className="m-0">{children}</dl>
}
