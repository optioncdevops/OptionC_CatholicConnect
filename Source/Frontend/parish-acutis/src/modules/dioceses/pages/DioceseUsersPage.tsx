import { useMemo, useState } from 'react'
import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage, type PageQuery } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { loadAllDioceseUsers, useDioceseUsers } from '../hooks/useDioceses'
import type { DioceseUser } from '../types/Diocese.types'
import { DIOCESE_PATHS, dioceseIdFromState } from '../utils/dioceseUtils'

const PAGE_TITLE = 'Diocese Users'

/**
 * The users of one diocese (legacy `/diocese-users/:id`), read only: paged, sorted and searched on the server. The diocese id comes in
 * `location.state`. The column ids are the sort keys the API whitelists (`name`, `email`, `role`, `status`). There is no password column
 * and no sign-in button (deferred).
 */
export default function DioceseUsersPage() {
  //#region Hooks
  const navigate = useNavigate()
  const id = dioceseIdFromState(useLocation().state)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  //#endregion

  //#region Functions
  const query: PageQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
  }
  const { data, isLoading, isFetching, error } = useDioceseUsers(id ?? 0, query)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DioceseUser>[]>(() => [
    { id: 'name', header: 'Name', accessorFn: (user) => `${user.lastName}, ${user.firstName}` },
    { id: 'role', header: 'Role', accessorFn: (user) => user.roleName },
    { id: 'email', header: 'Email', accessorKey: 'email' },
    {
      id: 'status',
      header: 'Active',
      accessorFn: (user) => (user.isActive ? 'Active' : 'Inactive'),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{row.original.isActive ? 'Active' : 'Inactive'}</Badge>,
    },
    {
      id: 'isLocked',
      header: 'Locked',
      accessorFn: (user) => (user.isLocked ? 'Yes' : 'No'),
      cell: ({ row }) => <Badge tone={row.original.isLocked ? 'danger' : 'neutral'}>{row.original.isLocked ? 'Yes' : 'No'}</Badge>,
      enableSorting: false,
    },
    { id: 'isAdministrator', header: 'Administrator', accessorFn: (user) => (user.isAdministrator ? 'Yes' : 'No'), enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={DIOCESE_PATHS.list} replace />

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnBackToDioceseDetails" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(DIOCESE_PATHS.list) }}>Back To Diocese Details</Button>}
      />
      <Show when={data?.dioceseName}>
        <Text id="txtDioceseName" weight="semibold">{data?.dioceseName}</Text>
      </Show>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblDioceseUsers"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.userId)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name or email..."
        exportFileName="diocese-users"
        emptyTitle="No Users Found"
        emptyDescription="Try a different search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        exportAll={{ load: () => loadAllDioceseUsers(id ?? 0, query), onError: (e) => { notify.failure(PAGE_TITLE, e) } }}
      />
    </Stack>
  )
  //#endregion
}
