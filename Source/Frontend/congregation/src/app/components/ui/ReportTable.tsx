import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

/** One column of a report table. */
export interface ReportTableColumn {
  /** Stable key of the column (`previousYear`). */
  key: string
  /** The header text (Title Case). */
  header: string
  /** `end` for figures: they line up on their right edge. The first column is always the row heading and starts at the left. */
  align?: 'start' | 'end'
}

/** One row of a report table: one cell per column, in column order. */
export interface ReportTableRow {
  id: string
  cells: readonly ReactNode[]
  /** The closing row of a total: bold, on a shaded band, with a rule above it. */
  total?: boolean
}

export interface ReportTableProps {
  /** Id of the table (`tblCensusHouseholds`). */
  id: string
  /** The accessible name of the table (the title of its card). */
  label: string
  columns: readonly ReportTableColumn[]
  rows: readonly ReportTableRow[]
  /** The text shown when there is no row. */
  emptyText?: string
}

/**
 * A quiet, read-only table for a report or a statement: the header over the columns, one row per line with a hairline between rows, the figures on the right edge in digits of equal width, and an optional total row.
 * It has no search, sort, paging, toolbar or column menu: use `DataTable` for a list a person works with. It scrolls sideways inside its own box on a narrow screen.
 */
export function ReportTable({ id, label, columns, rows, emptyText = 'No Figures.' }: ReportTableProps) {
  if (rows.length === 0) return <p id={id} className="px-1 py-4 text-sm text-fg-muted">{emptyText}</p>
  return (
    <div className="overflow-x-auto">
      <table id={id} aria-label={label} className="w-full border-collapse text-sm">
        <thead>
          <tr className="border-b border-line-strong">
            {columns.map((column, index) => (
              <th key={column.key} scope="col" className={cn('px-3 py-2.5 text-xs font-semibold tracking-wide whitespace-nowrap text-fg-muted uppercase first:pl-0 last:pr-0', index > 0 && column.align !== 'start' ? 'text-right' : 'text-left')}>{column.header}</th>
            ))}
          </tr>
        </thead>
        <tbody>
          {rows.map((row) => (
            <tr key={row.id} className={cn('border-b border-line last:border-b-0 hover:bg-surface-muted/50', row.total && 'border-t border-t-line-strong bg-surface-muted/60 font-bold')}>
              {row.cells.map((cell, index) => {
                const column = columns[index]
                const heading = index === 0
                const Cell = heading ? 'th' : 'td'
                return (
                  <Cell key={column?.key ?? String(index)} scope={heading ? 'row' : undefined} className={cn('px-3 py-2.5 first:pl-0 last:pr-0', heading ? 'text-left font-medium text-fg' : column?.align === 'start' ? 'text-left text-fg' : 'text-right text-fg tabular-nums', row.total && 'font-bold')}>
                    {cell}
                  </Cell>
                )
              })}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
