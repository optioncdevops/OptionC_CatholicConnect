import { useCallback, useMemo, useState } from 'react'
import { ArrowLeft, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, PagePanel, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useAdHocReportList, useDeleteAdHocReport } from '../hooks/useAdHocReports'
import type { AdHocReportSummary } from '../types/AdHocReport.types'
import { AD_HOC_LIST_TITLE } from '../utils/adHocReportUtils'
import { SCHOOL_REPORT_PATHS } from '../utils/schoolReportUtils'

/**
 * The saved ad hoc reports the user may see: their own and the ones shared with staff (legacy "Ad Hoc Reports" of the report list). A row
 * opens the builder; Add and Delete need Read/Write, which the Diocese API checks again. The legacy API lets any user of the diocese delete
 * any ad hoc report of the diocese (Inventory H, finding 2). The catalogue comes whole, so the table pages and searches in the browser.
 */
export default function AdHocReportListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(SCHOOL_REPORT_PATHS.list)
  const { data, isLoading, isFetching, error } = useAdHocReportList()
  const remove = useDeleteAdHocReport()
  //#endregion

  //#region States
  const [toDelete, setToDelete] = useState<AdHocReportSummary | null>(null)
  //#endregion

  //#region Handlers
  const handleOpen = useCallback((report: AdHocReportSummary) => {
    if (report.type) void navigate(SCHOOL_REPORT_PATHS.editAdHoc, { state: { type: report.type, id: report.id } })
  }, [navigate])

  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(AD_HOC_LIST_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(AD_HOC_LIST_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AdHocReportSummary>[]>(() => [
    actionsColumn<AdHocReportSummary>((report) => [
      { key: 'open', id: 'menuItemOpenAdHocReport', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, disabled: report.type === undefined, onSelect: () => { handleOpen(report) } },
      ...(access.canWrite ? [{ key: 'delete', id: 'menuItemDeleteAdHocReport', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(report) } }] : []),
    ]),
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'typeLabel', header: 'Type', accessorKey: 'typeLabel' },
    { id: 'category', header: 'Category', accessorKey: 'category' },
    { id: 'description', header: 'Description', accessorKey: 'description', enableSorting: false },
  ], [access.canWrite, handleOpen])
  //#endregion

  //#region Render
  const actions = (
    <Row gap={2}>
      <Button id="btnBackToSchoolReports" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(SCHOOL_REPORT_PATHS.list) }}>Back</Button>
      <Show when={access.canWrite}>
        <Button id="btnAddAdHocReport" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(SCHOOL_REPORT_PATHS.addAdHoc, { state: { type: 'student' } }) }}>Add Ad Hoc Report</Button>
      </Show>
    </Row>
  )
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={AD_HOC_LIST_TITLE} actions={actions} />
      <PagePanel>
        <Show when={error}>
          <Alert tone="danger" title={AD_HOC_LIST_TITLE}>{errorMessage(error)}</Alert>
        </Show>
        <DataTable
          id="tblAdHocReports"
          level="secondary"
          columns={columns}
          data={data ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          exportFileName="ad-hoc-reports"
          onRowClick={handleOpen}
          emptyTitle="No Ad Hoc Reports Found"
          emptyDescription={access.canWrite ? 'Add the first ad hoc report.' : 'No ad hoc report is shared with you.'}
        />
      </PagePanel>
      <ConfirmDialog
        id="dlgDeleteAdHocReport"
        open={toDelete !== null}
        title="Delete Ad Hoc Report"
        message="Are you sure to delete this Ad Hoc Report?"
        recordName={toDelete?.name}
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
