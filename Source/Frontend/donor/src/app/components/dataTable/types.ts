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
    /** Keep the column out of the column-visibility menu and CSV export (an actions column). */
    system?: boolean
    /** Header text for the visibility menu and CSV when `header` is not a plain string. */
    title?: string
    /** As narrow as its content (the row actions and the selection box), instead of a share of the table width. */
    fit?: boolean
    /** The least width of a column that holds a control (an amount box, a picker), so the control stays readable: sm 8rem, md 10rem, lg 14rem. */
    minWidth?: 'sm' | 'md' | 'lg'
    /** The header text may wrap onto two lines (a long header over a narrow control), instead of widening the column. */
    wrapHeader?: boolean
    /** The cell text stays on one line. Every data cell now does by default (owner request 2026-12-07); kept so the pages that set it need no change. */
    nowrap?: boolean
    /** The cell text may wrap onto several lines, against the one-line default. */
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

export const INITIAL_TABLE_STATE: TableState = { pageIndex: 0, pageSize: 25, sorting: [], search: '' }

/** Server-side mode: the rows are one page, `total` is the whole count, and every change goes back through `onStateChange`. */
export interface ServerSideConfig {
  total: number
  state: TableState
  onStateChange: (state: TableState) => void
}

/**
 * Export of the whole filtered list in server mode: `load` returns every row that matches the current search, sort and filters (the page
 * collects them with `fetchAllPages`), `onError` reports a failed load (the page shows the toast). Without it the export button writes only the page on screen.
 */
export interface ExportAllConfig<T> {
  load: () => Promise<T[]>
  onError: (error: unknown) => void
}
