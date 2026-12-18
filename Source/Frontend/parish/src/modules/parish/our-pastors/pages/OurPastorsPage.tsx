import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge } from '@app/components/ui'
import { useOurPastors } from '../hooks/useOurPastors'
import type { PastorRow } from '../types/OurPastors.types'
import { clergyRoleTone } from '../utils/ourPastorsUtils'

const PAGE_TITLE = 'Our Pastors'

/**
 * Our Pastors (legacy `view-our-pastors`): the current parish priest, pastors and other clergy of the parish with their role and e-mail, a bounded list in client mode.
 * The history of past pastors returns with the priest history of the Diocese portal (deferred).
 */
export default function OurPastorsPage() {
  //#region Hooks
  const { data, isLoading, isFetching, error } = useOurPastors()
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<PastorRow>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'role', header: 'Role', accessorKey: 'roleName', cell: ({ row }) => <Badge tone={clergyRoleTone(row.original)}>{row.original.roleName}</Badge> },
    { id: 'email', header: 'Email', accessorFn: (row) => row.email || '-' },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblPastors"
        columns={columns}
        data={data ?? []}
        getRowId={(row) => String(row.userId)}
        loading={isLoading || isFetching}
        exportFileName="our-pastors"
        emptyTitle="No Pastors Found"
        emptyDescription="The parish priest and clergy are assigned on the Parish page."
      />
    </Stack>
  )
  //#endregion
}
