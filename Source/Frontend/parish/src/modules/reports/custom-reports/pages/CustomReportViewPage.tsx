import { useMemo, useState } from 'react'
import { ArrowLeft, FileSpreadsheet, Pencil, Printer } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { saveFile } from '@app/utilities/fileDownload'
import { intToText } from '@app/utilities/valueConvert'
import { useCustomReport, useCustomReportRun, useExportCustomReport } from '../hooks/useCustomReports'
import type { CustomReportRow } from '../types/CustomReport.types'
import { CUSTOM_REPORT_PATHS, customReportCell, customReportFileName, customReportIdFromState, customReportTypeText, toRunQuery } from '../utils/customReportUtils'

/**
 * The custom report viewer (`/custom-report`, the id in `location.state`; legacy `view-Custom-Report-byId`): the saved report run on the server, paged, with
 * Print (every row, at most 2,000, with the letterhead) and Export To Excel (at most 20,000 rows, typed columns), Edit for Read/Write and Back to the list.
 */
export default function CustomReportViewPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess(CUSTOM_REPORT_PATHS.list)
  const id = customReportIdFromState(location.state)
  const report = useCustomReport(id)
  const exportReport = useExportCustomReport()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const run = useCustomReportRun(id === undefined || report.data === undefined ? undefined : toRunQuery(id, state))
  //#endregion

  //#region Functions
  const pageTitle = report.data?.name ?? 'Custom Report'
  //#endregion

  //#region Handlers
  const download = () => {
    if (id === undefined || !report.data) return
    const fileName = customReportFileName(report.data.name)
    exportReport.mutate(id, { onSuccess: (file) => { saveFile(file, fileName) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }
  //#endregion

  //#region Columns
  const data = run.data
  const columns = useMemo<ColumnDef<CustomReportRow>[]>(
    () => (data?.columns ?? []).map((column, index) => ({ id: intToText(column.id), header: column.label, accessorFn: (row) => customReportCell(row.values[index], column), enableSorting: false })),
    [data],
  )
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={CUSTOM_REPORT_PATHS.list} replace />
  if (report.isLoading) return <PageSpinner />
  if (report.error || !report.data) return <Alert tone="danger" title={pageTitle}>{errorMessage(report.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={pageTitle}
        description={`${report.data.code} | ${customReportTypeText(report.data.reportType)} Report${report.data.description ? ` | ${report.data.description}` : ''}`}
        actions={
          <Row gap={2}>
            <Button id="btnBackToCustomReports" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(CUSTOM_REPORT_PATHS.list) }}>Back</Button>
            <Show when={access.canWrite}>
              <Button id="btnEditCustomReport" variant="outline" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate(CUSTOM_REPORT_PATHS.edit, { state: { id } }) }}>Edit</Button>
            </Show>
          </Row>
        }
      />
      <Show when={run.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(run.error)}</Alert>
      </Show>
      <DataTable
        id="tblCustomReport"
        searchable={false}
        columns={columns}
        data={data?.rows ?? []}
        getRowId={(row) => intToText(row.id)}
        loading={run.isLoading || run.isFetching}
        toolbarActions={
          <Row gap={2}>
            <Button id="btnPrintCustomReport" variant="outline" startIcon={<Icon as={Printer} />} disabled={!data || data.totalCount === 0} onClick={() => { void navigate(CUSTOM_REPORT_PATHS.print, { state: { id } }) }}>Print</Button>
            <Button id="btnExportCustomReport" variant="outline" startIcon={<Icon as={FileSpreadsheet} />} disabled={!data || data.totalCount === 0} loading={exportReport.isPending} onClick={download}>Export To Excel</Button>
          </Row>
        }
        emptyTitle="No Rows Found"
        emptyDescription="The parish has no one of this report type yet."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
