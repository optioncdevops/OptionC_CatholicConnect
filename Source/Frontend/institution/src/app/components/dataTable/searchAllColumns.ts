import type { Row } from '@tanstack/react-table'

/** The one placeholder of the search box of every grid: the same text everywhere, so a page cannot promise a narrower or wider search than the others. */
export const SEARCH_PLACEHOLDER = 'Search...'

/** Cache of the searchable text of a row (the text never changes while the row object is the same). */
const rowText = new WeakMap<object, string>()

/** Collects the text and numbers of a value (an object or a list down to two levels), skipping flags and empty values. */
const textOf = (value: unknown, depth = 0): string => {
  if (value === null || value === undefined) return ''
  if (typeof value === 'string') return value
  if (typeof value === 'number') return String(value)
  if (depth >= 2) return ''
  if (Array.isArray(value)) return value.map((item) => textOf(item, depth + 1)).join(' ')
  if (typeof value === 'object') return Object.values(value).map((item) => textOf(item, depth + 1)).join(' ')
  return ''
}

/**
 * The filter of a client-side grid: a row matches when every word typed is found, in any case, in any of its columns (the value of each accessor column and the fields of the row
 * behind the columns that only draw a cell). A server-side grid is searched by its API, not here.
 */
export const searchAllColumns = <T,>(row: Row<T>, _columnId: string, filterValue: unknown): boolean => {
  const words = (typeof filterValue === 'string' ? filterValue : '').trim().toLowerCase().split(/\s+/).filter(Boolean)
  if (words.length === 0) return true
  let text = rowText.get(row.original as object)
  if (text === undefined) {
    text = `${textOf(row.original)} ${row.getAllCells().map((cell) => textOf(cell.getValue())).join(' ')}`.toLowerCase()
    rowText.set(row.original as object, text)
  }
  return words.every((word) => text.includes(word))
}
