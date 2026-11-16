import { useMemo } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Skeleton } from '@app/components/ui'
import type { CustomReportRow, CustomReportRunResult } from '../types/CustomReport.types'
import { CUSTOM_REPORT_TITLE, toRunColumns } from '../utils/customReportUtils'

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
}

/**
 * The result of a custom report run: the table columns come from the headers the API answered (there is no per-type row type) and each row array is read by position. It is
 * server-bound: the page, the search and the export of every row go through the API; a run has no sortable column. A failed run shows an alert titled with the page title.
 */
export function CustomReportResultTable({ id, result, loading, error, state, onStateChange, loadAll, exportFileName }: CustomReportResultTableProps) {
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
        <DataTable level="secondary"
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
    </Stack>
  )
  //#endregion
}
