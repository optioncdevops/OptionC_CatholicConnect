import type { ReactNode } from 'react'
import { Printer } from '@app/components/icons/fontAwesome'
import { Button } from './Button'
import { Icon } from './Icon'

/** One column of a printable table. */
export interface PrintableTableColumn<T> {
  /** Stable key of the column (`familyName`). */
  key: string
  /** The header text (Title Case). */
  header: string
  /** The cell of a row; an empty one (`undefined`, `null`, `''`) prints `-`. */
  cell: (row: T) => ReactNode
  /** `end` for numbers. */
  align?: 'start' | 'end'
}

export interface PrintableTableProps<T> {
  /** Id of the sheet (`docBirthdayReport`). */
  id: string
  /** The report title (`Birthday Report`). */
  title: string
  /** The letterhead under the logo: the issuer's name first, then its address or other lines; empty lines are skipped. */
  letterhead?: readonly (string | null | undefined)[]
  /** The logo image URL (a `data:` URL built with `toImageDataUrl`), or nothing. */
  logoSrc?: string
  /** Accessible name of the logo. */
  logoAlt?: string
  /** The lines under the title (the filters of the report); empty lines are skipped. */
  subtitle?: readonly (string | null | undefined)[]
  columns: readonly PrintableTableColumn<T>[]
  rows: readonly T[]
  /** A stable key per row (its id); the row's position is given for a row that has no id of its own. */
  getRowKey: (row: T, index: number) => string
  /** The line under the table (`Printed On 11/15/2026 10:30 AM By Jane Doe`). */
  footer?: string
  /** The text of an empty table. */
  emptyText?: string
  /** Id of the Print button (`btnPrintReport`); without it the sheet has no toolbar. */
  printButtonId?: string
  /** Other toolbar buttons shown before Print (a Back button); the toolbar is not printed. */
  actions?: ReactNode
  /** True for a sheet that exists only on paper: it is hidden on screen (no toolbar, no card) and shown when the browser prints, so a page can fill it with every row and call `window.print()`. */
  printOnly?: boolean
}

const isEmpty = (value: ReactNode) => value === undefined || value === null || value === ''
const filled = (lines: readonly (string | null | undefined)[] | undefined) => (lines ?? []).filter((line): line is string => typeof line === 'string' && line.trim() !== '')

/**
 * A report laid out for paper: a toolbar with Print that is not printed, then the sheet with the letterhead, the title, the filter lines, the table (its header
 * repeats on every printed page) and the footer line. When the browser prints, only the sheet is printed (`.print-area`, base.css), in black on white.
 */
export function PrintableTable<T>({ id, title, letterhead, logoSrc, logoAlt, subtitle, columns, rows, getRowKey, footer, emptyText = 'No Rows To Print.', printButtonId, actions, printOnly = false }: PrintableTableProps<T>) {
  const lines = filled(letterhead)
  const filters = filled(subtitle)
  return (
    <div className={printOnly ? 'hidden print:block' : 'flex flex-col gap-4'}>
      {!printOnly && printButtonId && (
        <div className="no-print flex flex-wrap items-center justify-end gap-2">
          {actions}
          <Button id={printButtonId} startIcon={<Icon as={Printer} />} onClick={() => { window.print() }}>Print</Button>
        </div>
      )}
      <article id={id} aria-label={title} className="print-area flex w-full flex-col gap-4 rounded-2xl border border-line bg-surface p-6 text-fg shadow-card print:rounded-none print:border-0 print:bg-white print:p-0 print:text-black print:shadow-none">
        <header className="flex flex-col items-center gap-1 border-b border-line pb-3 text-center print:border-black">
          {logoSrc && <img src={logoSrc} alt={logoAlt ?? ''} className="h-16 w-auto object-contain" />}
          {lines.map((line, index) => (
            <p key={`${String(index)}-${line}`} className={index === 0 ? 'font-heading text-lg font-semibold' : 'text-sm text-fg-muted print:text-black'}>{line}</p>
          ))}
        </header>
        <div className="flex flex-col items-center gap-1 text-center">
          <h1 className="font-heading text-xl font-semibold tracking-wide">{title}</h1>
          {filters.map((line, index) => (
            <p key={`${String(index)}-${line}`} className="text-xs text-fg-muted print:text-black">{line}</p>
          ))}
        </div>
        <div className="overflow-x-auto print:overflow-visible">
          <table className="w-full border-collapse text-xs">
            <thead>
              <tr className="border-b border-line-strong print:border-black">
                {columns.map((column) => (
                  <th key={column.key} scope="col" className={`px-2 py-1.5 font-semibold ${column.align === 'end' ? 'text-right' : 'text-left'}`}>{column.header}</th>
                ))}
              </tr>
            </thead>
            <tbody>
              {rows.length === 0 && (
                <tr>
                  <td colSpan={columns.length} className="px-2 py-6 text-center text-fg-muted print:text-black">{emptyText}</td>
                </tr>
              )}
              {rows.map((row, index) => (
                <tr key={getRowKey(row, index)} className="border-b border-line break-inside-avoid print:border-gray-400">
                  {columns.map((column) => {
                    const value = column.cell(row)
                    return <td key={column.key} className={`px-2 py-1 align-top break-words ${column.align === 'end' ? 'text-right' : 'text-left'}`}>{isEmpty(value) ? '-' : value}</td>
                  })}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        {footer && <p className="text-xs text-fg-muted print:text-black">{footer}</p>}
      </article>
    </div>
  )
}
