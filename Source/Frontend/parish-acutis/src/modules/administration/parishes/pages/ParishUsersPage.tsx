import { useCallback, useMemo, useState } from 'react'
import { ArrowLeft, LogIn } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage, type PageQuery } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { joinFilled } from '@app/utilities/valueConvert'
import { loadAllParishUsers, useCreateParishUserLoginTransfer, useParishUsers } from '../hooks/useParishes'
import type { ParishUser } from '../types/Parish.types'
import { PARISH_PATHS, parishIdFromState, toAutoLoginUrl } from '../utils/parishUtils'

const PAGE_TITLE = 'Parish Users'

/**
 * The users of one parish (`/parish-users`, the parish id in `location.state`), read only: paged, sorted and searched on the server. The
 * column ids are the sort keys the API whitelists (`name`, `email`, `role`, `status`). There is no password column. A Read/Write user signs in
 * to the Parish portal as any user of the row (Sign In, script 924); an inactive or locked user cannot be chosen.
 */
export default function ParishUsersPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const id = parishIdFromState(location.state)
  const access = useFeatureAccess(PARISH_PATHS.list)
  const signIn = useCreateParishUserLoginTransfer()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const query: PageQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
  }
  const { data, isLoading, isFetching, error } = useParishUsers(id ?? 0, query)
  //#endregion

  //#region Handlers
  /** Sign in as one user of the parish: the API makes a single-use transfer and the Parish portal opens in a new tab (no toast: the tab is the feedback). */
  const createTransfer = signIn.mutate
  const handleSignIn = useCallback((parishId: number, userId: number) => {
    createTransfer({ id: parishId, userId }, {
      onSuccess: (result) => { openInNewTab(toAutoLoginUrl(result.data)) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }, [createTransfer])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ParishUser>[]>(() => [
    ...(access.canWrite && id !== undefined
      ? [actionsColumn<ParishUser>((user) => [
          { key: 'signIn', id: 'menuItemSignInParishUser', label: 'Sign In', icon: <Icon as={LogIn} />, disabled: signIn.isPending || !user.isActive || user.isLocked, onSelect: () => { handleSignIn(id, user.userId) } },
        ])]
      : []),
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
  ], [access.canWrite, id, handleSignIn, signIn.isPending])
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={PARISH_PATHS.list} replace />

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnBackParishDetails" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(PARISH_PATHS.list) }}>Back To Parish Details</Button>}
      />
      <Show when={data}>
        <Text id="txtParishUsersParish" tone="muted">{joinFilled([data?.parishName, data?.dioceseName], ' - ')}</Text>
      </Show>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblParishUsers"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.userId)}
        loading={isLoading || isFetching}
        exportFileName="parish-users"
        emptyTitle="No Users Found"
        emptyDescription="Try a different search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        exportAll={{ load: () => loadAllParishUsers(id ?? 0, query), onError: (e) => { notify.failure(PAGE_TITLE, e) } }}
      />
    </Stack>
  )
  //#endregion
}
