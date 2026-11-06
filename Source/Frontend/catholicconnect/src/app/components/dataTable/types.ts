import type { RowData, SortingState } from '@tanstack/react-table'

declare module '@tanstack/react-table' {
  // The generics must match the library's declaration even though the fields do not use them.
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  interface ColumnMeta<TData extends RowData, TValue> {
    /** Text alignment of the header and cells. */
    align?: 'left' | 'right' | 'center'
    /** Keep the column out of the column-visibility menu and CSV export (an actions column). */
    system?: boolean
    /** Header text for the visibility menu and CSV when `header` is not a plain string. */
    title?: string
  }
}

/** The query state of a table: the page, the sort and the search text. In server mode the owner keeps it and fetches with it. */
export interface TableState {
  pageIndex: number
  pageSize: number
  sorting: SortingState
  search: string
}

export const INITIAL_TABLE_STATE: TableState = { pageIndex: 0, pageSize: 10, sorting: [], search: '' }

/** Server-side mode: the rows are one page, `total` is the whole count, and every change goes back through `onStateChange`. */
export interface ServerSideConfig {
  total: number
  state: TableState
  onStateChange: (state: TableState) => void
}
