import { useMemo } from 'react'
import { Eye, Pencil } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useMassChurches } from '../hooks/useMassSchedule'
import type { MassChurch } from '../types/MassSchedule.types'
import { parishOwnChurches } from '../utils/massScheduleUtils'

const PAGE_TITLE = 'Mass Schedule'

/**
 * Mass Schedule (legacy `mass-schedule`): the parish's own church with the number of its schedules (a bounded list, read whole; the mission parishes the API also
 * answers are not shown in the Parish app, owner decision); a row opens the read-only schedule, or its management when the role may write.
 */
export default function MassChurchListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/mass-schedule')
  const { data, isLoading, isFetching, error } = useMassChurches()
  const churches = useMemo(() => parishOwnChurches(data ?? []), [data])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MassChurch>[]>(() => [
    { id: 'name', header: 'Church', accessorKey: 'name' },
    { id: 'city', header: 'City', accessorFn: (row) => row.city ?? '-' },
    { id: 'scheduleCount', header: 'Schedules', accessorKey: 'scheduleCount' },
    actionsColumn<MassChurch>((row) => [
      { key: 'view', id: 'menuItemViewMassSchedule', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/view-mass-schedule', { state: { churchId: row.id } }) } },
      ...(access.canWrite
        ? [{ key: 'edit', id: 'menuItemManageMassSchedule', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-mass-schedule', { state: { churchId: row.id } }) } }]
        : []),
    ]),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblMassChurches"
        columns={columns}
        data={churches}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/view-mass-schedule', { state: { churchId: row.id } }) }}
        loading={isLoading || isFetching}
        emptyTitle="No Churches Found"
        emptyDescription="The parish's church appears here."
      />
    </Stack>
  )
  //#endregion
}