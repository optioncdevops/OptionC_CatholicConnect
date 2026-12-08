import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { CardLink } from './CardLink'

/** One recent entry of a register: the name, a second line (the date) and the page that opens it. */
export interface RegisterEntry {
  id: string
  primary: string
  secondary?: string
  /** The page the entry opens (`state: { id }`); a plain line when absent. */
  to?: string
  state?: unknown
}

/** One section of a register list: an icon, the title, the latest entries (or the empty sentence) and View All. */
export interface RegisterRow {
  id: string
  title: string
  icon: ReactNode
  entries: readonly RegisterEntry[]
  /** The sentence shown when there is no entry ("No recent baptisms."). */
  emptyText: string
  /** The register's list page; no link when the menu does not show it. */
  viewAllPath?: string
}

/**
 * Registers as tiles in two columns inside one section (a last odd tile takes the full row): a small neutral icon tile and the register name with View All on the first line, then the latest entries as compact lines (or one
 * quiet sentence). Heights follow the content.
 */
export function RegisterList({ id, rows }: { id: string; rows: readonly RegisterRow[] }) {
  return (
    <ul className="grid gap-3 sm:grid-cols-2">
      {rows.map((row) => (
        <li key={row.id} id={`${id}${row.id}`} className="rounded-lg border border-line bg-surface-muted/50 p-4 sm:[&:last-child:nth-child(odd)]:col-span-2 dark:bg-surface">
          <div className="flex items-center justify-between gap-3">
            <span className="flex min-w-0 items-center gap-3">
              <span className="flex size-8 shrink-0 items-center justify-center rounded-lg bg-surface-muted text-base text-fg-muted" aria-hidden>{row.icon}</span>
              <span className="text-base font-semibold text-fg">{row.title}</span>
            </span>
            {row.viewAllPath ? <CardLink id={`lnk${id}${row.id}ViewAll`} to={row.viewAllPath} arrow description={`View all ${row.title.toLowerCase()}`}>View All</CardLink> : null}
          </div>
          {row.entries.length === 0 ? (
            <p className="mt-1 pl-11 text-sm text-fg-muted">{row.emptyText}</p>
          ) : (
            <ul className="mt-1 pl-11">
              {row.entries.map((entry) => (
                <li key={entry.id} className="flex items-baseline justify-between gap-3 py-0.5 text-[0.9375rem]">
                  {entry.to ? (
                    <Link to={entry.to} state={entry.state} className="min-w-0 rounded-sm font-medium text-primary-700 underline-offset-4 hover:underline focus-visible:ring-2 focus-visible:ring-primary-500/50 focus-visible:outline-none dark:text-primary-300">{entry.primary}</Link>
                  ) : (
                    <span className="min-w-0 font-medium text-fg">{entry.primary}</span>
                  )}
                  {entry.secondary ? <span className="shrink-0 text-sm text-fg-muted">{entry.secondary}</span> : null}
                </li>
              ))}
            </ul>
          )}
        </li>
      ))}
    </ul>
  )
}
