import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { useSchoolStatus } from '../../hooks/useDataRequests'
import type { SchoolStatus } from '../../types/DataRequest.types'
import { DATA_REQUEST_TITLE, acceptedText } from '../../utils/dataRequestUtils'

/**
 * The submission status of each school of the diocese over the active requests (legacy "School View"), read-only. The legacy API sends the
 * whole list (client-mode table). "Due This Month" counts past-due requests too, as the legacy procedure does.
 */
export function SchoolStatusTab() {
  //#region Hooks
  const { data, isLoading, isFetching, error } = useSchoolStatus()
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SchoolStatus>[]>(() => [
    { id: 'name', header: 'School Name', accessorKey: 'name' },
    { id: 'dueThisMonth', header: 'Accepted Due This Month', accessorFn: (school) => acceptedText({ accepted: school.acceptedThisMonth, total: school.neededThisMonth }), enableSorting: false },
    { id: 'needed', header: 'Total Submissions', accessorKey: 'needed', meta: { align: 'right' } },
    { id: 'missing', header: 'Missing', accessorKey: 'missing', meta: { align: 'right' } },
    { id: 'pending', header: 'New', accessorKey: 'pending', meta: { align: 'right' } },
    { id: 'accepted', header: 'Accepted', accessorKey: 'accepted', meta: { align: 'right' } },
    { id: 'rejected', header: 'Rejected', accessorKey: 'rejected', meta: { align: 'right' } },
    { id: 'withdrawn', header: 'School Withdrawn', accessorKey: 'withdrawn', meta: { align: 'right' } },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={DATA_REQUEST_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblDataRequestSchools"
        columns={columns}
        data={data ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by school..."
        exportFileName="data-request-school-status"
        emptyTitle="No Schools Found"
        emptyDescription="The school system lists no school for this diocese."
      />
    </Stack>
  )
  //#endregion
}
