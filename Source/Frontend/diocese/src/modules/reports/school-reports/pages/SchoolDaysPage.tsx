import { useMemo, useState } from 'react'
import { ArrowLeft, CheckCircle2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useSchoolDays } from '../hooks/useSchoolReports'
import type { SchoolDaysRow } from '../types/SchoolReport.types'
import { SCHOOL_DAYS_TITLE, SCHOOL_REPORT_PATHS } from '../utils/schoolReportUtils'
import { SchoolDaysApprovalModal } from './partials/SchoolDaysApprovalModal'

/**
 * The instruction and professional days of each school's current school year and the diocese's approval of them (legacy `/school-days`;
 * reached from the School Reports catalogue). "Update Approval" needs Read/Write, which the Diocese API checks again. The legacy page's
 * link to the `SchoolDays.aspx` calendar is not carried over (it put the diocese in a client-built URL and has no API). The legacy API
 * sends every school of the diocese at once, so the table pages and searches in the browser.
 */
export default function SchoolDaysPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(SCHOOL_REPORT_PATHS.list)
  const { data, isLoading, isFetching, error } = useSchoolDays()
  //#endregion

  //#region States
  const [editing, setEditing] = useState<SchoolDaysRow | null>(null)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SchoolDaysRow>[]>(() => [
    ...(access.canWrite
      ? [actionsColumn<SchoolDaysRow>((school) => [
          { key: 'approve', id: 'menuItemUpdateApproval', label: 'Update Approval', icon: <Icon as={CheckCircle2} />, onSelect: () => { setEditing(school) } },
        ])]
      : []),
    { id: 'id', header: 'ID', accessorKey: 'id', meta: { align: 'right' } },
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'phone', header: 'Phone', accessorKey: 'phone', enableSorting: false },
    { id: 'instructionDays', header: 'Instruction Days', accessorKey: 'instructionDays', meta: { align: 'right' } },
    { id: 'professionalDays', header: 'Professional Days', accessorKey: 'professionalDays', meta: { align: 'right' } },
    { id: 'status', header: 'Approval Status', accessorKey: 'status' },
    { id: 'reason', header: 'Reason', accessorKey: 'reason', enableSorting: false },
  ], [access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={SCHOOL_DAYS_TITLE}
        actions={<Button id="btnBackToSchoolReports" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(SCHOOL_REPORT_PATHS.list) }}>Back</Button>}
      />
      <PagePanel>
        <Show when={error}>
          <Alert tone="danger" title={SCHOOL_DAYS_TITLE}>{errorMessage(error)}</Alert>
        </Show>
        <DataTable
          id="tblSchoolDays"
          level="secondary"
          columns={columns}
          data={data?.schools ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          exportFileName="school-days"
          onRowClick={access.canWrite ? (row) => { setEditing(row) } : undefined}
          emptyTitle="No Schools Found"
          emptyDescription="The school system lists no school of the diocese for the current school year."
        />
      </PagePanel>
      <SchoolDaysApprovalModal school={editing} statuses={data?.statuses ?? []} pageTitle={SCHOOL_DAYS_TITLE} onClose={() => { setEditing(null) }} />
    </Stack>
  )
  //#endregion
}
