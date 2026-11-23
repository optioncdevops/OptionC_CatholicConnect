import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useCustomReportList, useDeleteCustomReport } from '../hooks/useCustomReports'
import type { CustomReportSummary } from '../types/CustomReport.types'
import { CUSTOM_REPORT_PATHS, CUSTOM_REPORT_TITLE, toCustomReportListQuery } from '../utils/customReportUtils'

/**
 * The custom reports of the diocese (legacy custom report list): paged, sorted and searched on the server. View opens the viewer with the paged result of the report; Add, Edit and
 * Delete need the Read/Write right (a Read Only user can only view). A delete asks first and answers with the API's message. The id and the type travel in the router state.
 */
export default function CustomReportListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(CUSTOM_REPORT_PATHS.list)
  const remove = useDeleteCustomReport()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<CustomReportSummary | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error, refetch } = useCustomReportList(toCustomReportListQuery(state))
  //#endregion

  //#region Handlers
  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(CUSTOM_REPORT_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(CUSTOM_REPORT_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CustomReportSummary>[]>(() => [
    { id: 'code', header: 'Code', accessorKey: 'code' },
    { id: 'name', header: 'Report Name', accessorKey: 'name' },
    { id: 'type', header: 'Report Type', accessorKey: 'typeName' },
    { id: 'description', header: 'Report Description', accessorFn: (report) => report.description ?? '-' },
    actionsColumn<CustomReportSummary>((report) => [
      { key: 'view', id: 'menuItemViewCustomReport', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(CUSTOM_REPORT_PATHS.view, { state: { id: report.id, typeId: report.typeId } }) } },
      ...(access.canWrite
        ? [
            { key: 'edit', id: 'menuItemEditCustomReport', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(CUSTOM_REPORT_PATHS.edit, { state: { id: report.id, typeId: report.typeId } }) } },
            { key: 'delete', id: 'menuItemDeleteCustomReport', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(report) } },
          ]
        : []),
    ], (report) => report.name),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={CUSTOM_REPORT_TITLE}
        actions={access.canWrite ? (
          <Button id="btnAddCustomReport" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(CUSTOM_REPORT_PATHS.add) }}>Add Custom Report</Button>
        ) : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={CUSTOM_REPORT_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblCustomReports"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        searchPlaceholder="Search by name or code..."
        exportFileName="custom-reports"
        onRowClick={(row) => { void navigate(CUSTOM_REPORT_PATHS.view, { state: { id: row.id, typeId: row.typeId } }) }}
        emptyTitle="No Custom Reports Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first custom report.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteCustomReport"
        open={toDelete !== null}
        title="Delete Custom Report"
        message={`Delete ${toDelete?.name ?? 'This Report'}? This Cannot Be Undone.`}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={handleConfirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
