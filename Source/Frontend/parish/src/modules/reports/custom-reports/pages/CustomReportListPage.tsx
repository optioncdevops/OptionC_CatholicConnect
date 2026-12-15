import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, MenuDropdown } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useCustomReports, useDeleteCustomReport } from '../hooks/useCustomReports'
import type { CustomReportListRow } from '../types/CustomReport.types'
import { CUSTOM_REPORT_PATHS, CUSTOM_REPORT_TYPE_OPTIONS, customReportTypeText, toCustomReportQuery } from '../utils/customReportUtils'

const PAGE_TITLE = 'Custom Reports'

/**
 * Custom Reports (legacy `Custom-Report-Details`, feature 70; P73): the saved reports of the parish, paged, searched (the prefix of the name or the code) and
 * sorted on the server (`name`, `code`, `reportType`, `createdAt`). Create Report opens the builder of a type (Family, Member, Staff, Religious Orders Men,
 * Religious Orders Women); View runs a report, Edit opens its builder, Delete removes it (its code is never given again).
 */
export default function CustomReportListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(CUSTOM_REPORT_PATHS.list)
  const remove = useDeleteCustomReport()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<CustomReportListRow | null>(null)
  const { data, isLoading, isFetching, error } = useCustomReports(toCustomReportQuery(state))
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CustomReportListRow>[]>(() => [
    { id: 'code', header: 'Code', accessorKey: 'code' },
    { id: 'name', header: 'Report Name', accessorKey: 'name' },
    { id: 'reportType', header: 'Report Type', accessorFn: (row) => customReportTypeText(row.reportType) },
    { id: 'description', header: 'Report Description', accessorFn: (row) => row.description ?? '-', enableSorting: false },
    { id: 'columnCount', header: 'Columns', accessorFn: (row) => intToText(row.columnCount), enableSorting: false },
    { id: 'createdAt', header: 'Created On', accessorFn: (row) => formatDate(row.createdAt) },
    actionsColumn<CustomReportListRow>((row) => [
      { key: 'view', id: 'menuItemViewCustomReport', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(CUSTOM_REPORT_PATHS.view, { state: { id: row.id } }) } },
      ...(access.canWrite
        ? [
            { key: 'edit', id: 'menuItemEditCustomReport', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(CUSTOM_REPORT_PATHS.edit, { state: { id: row.id } }) } },
            { key: 'delete', id: 'menuItemDeleteCustomReport', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : []),
    ]),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <MenuDropdown
              id="menuCreateReport"
              render={(props) => <Button id="btnCreateReport" startIcon={<Icon as={Plus} />} {...props}>Create Report</Button>}
              items={CUSTOM_REPORT_TYPE_OPTIONS.map((option) => ({
                key: intToText(option.value),
                id: `menuItemCreate${option.label.replace(/\s/g, '')}Report`,
                label: `${option.label} Report`,
                onSelect: () => { void navigate(CUSTOM_REPORT_PATHS.add, { state: { reportType: option.value } }) },
              }))}
            />
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblCustomReports"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => intToText(row.id)}
        onRowClick={(row) => { void navigate(CUSTOM_REPORT_PATHS.view, { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        emptyTitle="No Custom Reports Found"
        emptyDescription={access.canWrite ? 'Try a different search, or create the first report.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteCustomReport"
        open={toDelete !== null}
        title="Delete Report"
        message="Are you sure to delete this Report? This cannot be undone."
        recordName={toDelete?.name}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
