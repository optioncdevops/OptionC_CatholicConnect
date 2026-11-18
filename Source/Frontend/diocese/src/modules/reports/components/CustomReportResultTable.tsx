import { useEffect, useMemo } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Skeleton } from '@app/components/ui'
import { usePrintRows, type ReportPrinter } from '../hooks/usePrintRows'
import type { CustomReportRow, CustomReportRunResult } from '../types/CustomReport.types'
import { CUSTOM_REPORT_TITLE, toRunColumns } from '../utils/customReportUtils'
import { searchLine } from '../utils/reportUtils'
import { ReportPrintSheet } from './ReportPrintSheet'

/** The rows of a report that cannot be read all at once (no `loadAll`): none. */
const NO_ROWS = (): Promise<CustomReportRow[]> => Promise.resolve([])

export interface CustomReportResultTableProps {
  /** Id of the table (`tblCustomReportResult`). */
  id: string
  /** The page the API answered, `undefined` until the first answer. */
  result: CustomReportRunResult | undefined
  loading: boolean
  /** The error of the run, if it failed. */
  error: unknown
  state: TableState
  onStateChange: (state: TableState) => void
  /** Reads every page of the run for the export of the whole report; without it (and without `exportFileName`) there is no export. */
  loadAll?: () => Promise<CustomReportRow[]>
  /** The file name of the CSV export (without the extension). */
  exportFileName?: string
  /** The title of the printed sheet (the report's name); the page title when not given. */
  printTitle?: string
  /** The lines printed under the title (the report's code and type); the search line is added from the table state. */
  printSubtitle?: readonly string[]
  /** Receives the printer of this table (`undefined` when it goes away) so the page-header Print button can print every row of the run. */
  onPrintChange?: (printer: ReportPrinter | undefined) => void
}

/**
 * The result of a custom report run: the table columns come from the headers the API answered (there is no per-type row type) and each row array is read by position. It is
 * server-bound: the page, the search and the export of every row go through the API; a run has no sortable column. A failed run shows an alert titled with the page title.
 */
export function CustomReportResultTable({ id, result, loading, error, state, onStateChange, loadAll, exportFileName, printTitle, printSubtitle, onPrintChange }: CustomReportResultTableProps) {
  //#region Hooks
  const { rows, printing, print } = usePrintRows(loadAll ?? NO_ROWS, CUSTOM_REPORT_TITLE)
  //#endregion

  //#region Effects
  const canPrint = loadAll !== undefined
  useEffect(() => {
    onPrintChange?.(canPrint ? { print, printing } : undefined)
    return () => { onPrintChange?.(undefined) }
  }, [onPrintChange, canPrint, print, printing])
  //#endregion

  //#region Functions
  const headers = result?.columns
  const columns = useMemo(() => toRunColumns(headers ?? []), [headers])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <Show when={error}>
        <Alert tone="danger" title={CUSTOM_REPORT_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={result === undefined && loading}>
        <Skeleton height="lg" />
      </Show>
      <Show when={result !== undefined}>
        <DataTable level="secondary" hidePrint
          id={id}
          columns={columns}
          data={result?.rows ?? []}
          loading={loading}
          searchPlaceholder="Search by first or last name..."
          exportFileName={loadAll ? exportFileName : undefined}
          emptyTitle="No People Found"
          emptyDescription="Try a different search."
          server={{ total: result?.totalCount ?? 0, state, onStateChange }}
          exportAll={loadAll ? { load: loadAll, onError: (e) => { notify.failure(CUSTOM_REPORT_TITLE, e) } } : undefined}
        />
      </Show>
      <ReportPrintSheet
        id={`doc${id.charAt(0).toUpperCase()}${id.slice(1)}`}
        title={printTitle ?? CUSTOM_REPORT_TITLE}
        subtitle={[...(printSubtitle ?? []), searchLine(state.search)]}
        columns={columns}
        rows={rows}
        getRowKey={(_row, index) => String(index)}
      />
    </Stack>
  )
  //#endregion
}
