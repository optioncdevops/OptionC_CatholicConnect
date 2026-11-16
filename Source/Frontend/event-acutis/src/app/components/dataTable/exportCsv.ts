import type { Column, Row } from '@tanstack/react-table'

const escapeCell = (value: unknown): string => {
  const text = value === null || value === undefined ? '' : value instanceof Date ? value.toISOString() : typeof value === 'object' ? JSON.stringify(value) : String(value)
  // A cell starting with = + - @ would be run as a formula by a spreadsheet: prefix it so it stays text.
  const safe = /^[=+\-@]/.test(text) ? `'${text}` : text
  return /[",\n\r]/.test(safe) ? `"${safe.replace(/"/g, '""')}"` : safe
}

const titleOf = <T,>(column: Column<T, unknown>): string => {
  const { header } = column.columnDef
  return column.columnDef.meta?.title ?? (typeof header === 'string' ? header : column.id)
}

/** Builds a CSV (with a BOM so Excel reads UTF-8) from the visible, non-system columns and the given rows. */
export function toCsv<T>(columns: Column<T, unknown>[], rows: Row<T>[]): string {
  const exportable = columns.filter((c) => !c.columnDef.meta?.system)
  const lines = [exportable.map((c) => escapeCell(titleOf(c))).join(',')]
  for (const row of rows) lines.push(exportable.map((c) => escapeCell(row.getValue(c.id))).join(','))
  return `${String.fromCharCode(0xfeff)}${lines.join('\r\n')}`
}

/**
 * Builds a CSV from the visible, non-system columns and plain data rows that are not on the table (every row of a server list fetched for
 * an export of the whole filtered list). A column's value is read through its accessor, so the header names and the cell text equal the page export.
 */
export function toCsvFromItems<T>(columns: Column<T, unknown>[], items: T[]): string {
  const exportable = columns.filter((c) => !c.columnDef.meta?.system)
  const lines = [exportable.map((c) => escapeCell(titleOf(c))).join(',')]
  items.forEach((item, index) => { lines.push(exportable.map((c) => escapeCell(c.accessorFn?.(item, index))).join(',')) })
  return `${String.fromCharCode(0xfeff)}${lines.join('\r\n')}`
}

export function downloadCsv(csv: string, fileName: string) {
  const url = URL.createObjectURL(new Blob([csv], { type: 'text/csv;charset=utf-8' }))
  try {
    const link = document.createElement('a')
    link.href = url
    link.download = fileName.endsWith('.csv') ? fileName : `${fileName}.csv`
    document.body.appendChild(link)
    link.click()
    link.remove()
  } finally {
    URL.revokeObjectURL(url)
  }
}

export { titleOf as columnTitle }
