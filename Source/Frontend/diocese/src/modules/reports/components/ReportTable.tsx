import { useEffect } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage, type PagedResult } from '@app/api/unwrapEnvelope'
import { DataTable, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { usePrintRows, type ReportPrinter } from '../hooks/usePrintRows'
import { searchLine } from '../utils/reportUtils'
import { ReportPrintSheet } from './ReportPrintSheet'

/** What a report tab takes from its page: the way to hand the page-header Print button the tab's printer. */
export interface ReportTabProps {
  onPrintChange?: (printer: ReportPrinter | undefined) => void
}

export interface ReportTableProps<T> {
  /** Id of the table (`tblDirectoryParishes`). */
  id: string
  /** The page title: the title of the alert of a failed load and of the toast of a failed export. */
  pageTitle: string
  columns: ColumnDef<T>[]
  /** The page the API answered, `undefined` until the first answer. */
  page: PagedResult<T> | undefined
  loading: boolean
  /** The error of the load, if it failed. */
  error: unknown
  state: TableState
  onStateChange: (state: TableState) => void
  /** Reads every page of the filtered list for the export of the whole report (see `useReportExport`). */
  loadAll: () => Promise<T[]>
  /** The file name of the CSV export (without the extension). */
  exportFileName: string
  getRowId: (row: T) => string
  searchPlaceholder?: string
  /** False for a report whose API takes no search text (the Pastor Transfer report). */
  searchable?: boolean
  emptyTitle: string
  emptyDescription?: string
  /** The filter lines printed under the title (`Parish: X`); the search line is added from the table state. */
  printSubtitle?: readonly string[]
  /** Receives the printer of this table (and `undefined` when it goes away) so the page-header Print button can print every row of the list. */
  onPrintChange?: (printer: ReportPrinter | undefined) => void
}

/**
 * The server-bound table of a report: the rows are one page, the paging, sort and search go back to the page, and Export CSV writes the WHOLE filtered list (`exportAll`), not
 * only the page on screen. A failed load shows an alert titled with the page title; a failed export shows the toast.
 */
export function ReportTable<T>({
  id, pageTitle, columns, page, loading, error, state, onStateChange, loadAll, exportFileName, getRowId, searchPlaceholder, searchable, emptyTitle, emptyDescription, printSubtitle, onPrintChange,
}: ReportTableProps<T>) {
  //#region Hooks
  const { rows, printing, print } = usePrintRows(loadAll, pageTitle)
  //#endregion

  //#region Effects
  useEffect(() => {
    onPrintChange?.({ print, printing })
    return () => { onPrintChange?.(undefined) }
  }, [onPrintChange, print, printing])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id={id}
        columns={columns}
        data={page?.items ?? []}
        getRowId={getRowId}
        loading={loading}
        searchable={searchable}
        searchPlaceholder={searchPlaceholder}
        exportFileName={exportFileName}
        hidePrint
        emptyTitle={emptyTitle}
        emptyDescription={emptyDescription}
        server={{ total: page?.totalCount ?? 0, state, onStateChange }}
        exportAll={{ load: loadAll, onError: (e) => { notify.failure(pageTitle, e) } }}
      />
      <ReportPrintSheet
        id={`doc${id.charAt(0).toUpperCase()}${id.slice(1)}`}
        title={pageTitle}
        subtitle={[...(printSubtitle ?? []), searchable === false ? undefined : searchLine(state.search)]}
        columns={columns}
        rows={rows}
        getRowKey={(row, index) => `${getRowId(row)}-${String(index)}`}
      />
    </Stack>
  )
  //#endregion
}
