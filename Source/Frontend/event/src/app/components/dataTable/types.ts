import type { RowData, SortingState } from '@tanstack/react-table'

declare module '@tanstack/react-table' {
  interface TableMeta<TData extends RowData> {
    /** Type anchor: the generic must match the library's declaration, so it is used here. Never set. */
    readonly _types?: readonly [TData]
    /** The id of the table (`tblUsers`); the row actions column derives the ids of its menu from it. */
    tableId?: string
  }

  interface ColumnMeta<TData extends RowData, TValue> {
    /** Type anchor: the generics must match the library's declaration, so they are used here. Never set. */
    readonly _types?: readonly [TData, TValue]
    /** Text alignment of the header and cells. */
    align?: 'left' | 'right' | 'center'
    /** The least width of a column that holds a control (an amount box, a picker), so the control stays readable: sm 8rem, md 10rem, lg 14rem. */
    minWidth?: 'sm' | 'md' | 'lg'
    /** Keep the column out of the column-visibility menu and CSV export (an actions column). */
    system?: boolean
    /** Header text for the visibility menu and CSV when `header` is not a plain string. */
    title?: string
    /** The cell text may wrap onto several lines. By default every data cell stays on one line and its column takes the width of the longest value (owner request 2026-12-07). */
    wrap?: boolean
  }
}

/** The query state of a table: the page, the sort and the search text. In server mode the owner keeps it and fetches with it. */
export interface TableState {
  pageIndex: number
  pageSize: number
  sorting: SortingState
  search: string
}

/** The page size that means "All": one page holding every row of a list the table holds in full (client mode; a server-bound list is capped at 100 by the API). */
export const ALL_ROWS_PAGE_SIZE = 100000

export const INITIAL_TABLE_STATE: TableState = { pageIndex: 0, pageSize: 25, sorting: [], search: '' }

/** Server-side mode: the rows are one page, `total` is the whole count, and every change goes back through `onStateChange`. */
export interface ServerSideConfig {
  total: number
  state: TableState
  onStateChange: (state: TableState) => void
  /** Offer an "All" row count: every page of the list is read (100 rows a call) and shown at once; only for a list that stays small (a member's own requests), never a growing one (F-14). */
  allowAll?: boolean
}

/**
 * Export of the whole filtered list in server mode: `load` returns every row that matches the current search, sort and filters (the page
 * collects them with `fetchAllPages`), `onError` reports a failed load (the page shows the toast). Without it the export button writes only the page on screen.
 */
export interface ExportAllConfig<T> {
  load: () => Promise<T[]>
  onError: (error: unknown) => void
}
