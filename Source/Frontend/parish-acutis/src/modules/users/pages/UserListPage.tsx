import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage, type PageQuery } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { idToText } from '@app/utilities/valueConvert'
import { loadAllUsers, useDeleteUser, useUserList } from '../hooks/useUsers'
import type { UserSummary } from '../types/User.types'
import { USER_PATHS, userFullName } from '../utils/userUtils'

const PAGE_TITLE = 'User Details'

/**
 * The Acutis users (`/user-details`): paged, sorted and searched on the server. The column ids are the sort keys the API
 * whitelists (`name`, `email`, `role`, `status`); the phone is not sortable.
 */
export default function UserListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(USER_PATHS.list)
  const remove = useDeleteUser()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<UserSummary | null>(null)
  const query: PageQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
  }
  const { data, isLoading, isFetching, error } = useUserList(query)
  //#endregion

  //#region Handlers
  const handleAdd = () => { void navigate(USER_PATHS.add) }

  const handleRowClick = (user: UserSummary) => { void navigate(USER_PATHS.edit, { state: { id: user.userId } }) }

  const handleConfirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate(toDelete.userId, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<UserSummary>[]>(() => [
    { id: 'name', header: 'Name', accessorFn: userFullName },
    { id: 'email', header: 'Email', accessorKey: 'email' },
    { id: 'officePhone', header: 'Phone', accessorFn: (user) => user.officePhone ?? '-', enableSorting: false },
    { id: 'role', header: 'Role', accessorFn: (user) => user.roleName },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (user) => (user.isActive ? 'Active' : 'Inactive'),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{row.original.isActive ? 'Active' : 'Inactive'}</Badge>,
    },
    ...(access.canWrite
      ? [actionsColumn<UserSummary>((user) => [
          { key: 'edit', id: 'menuItemEditUser', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(USER_PATHS.edit, { state: { id: user.userId } }) } },
          { key: 'delete', id: 'menuItemDeleteUser', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(user) } },
        ])]
      : []),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? <Button id="btnAddUser" startIcon={<Icon as={Plus} />} onClick={handleAdd}>Add User</Button> : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblUsers"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => idToText(row.userId)}
        loading={isLoading || isFetching}
        exportFileName="user-details"
        onRowClick={access.canWrite ? handleRowClick : undefined}
        emptyTitle="No Users Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first user.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        exportAll={{ load: () => loadAllUsers(query), onError: (e) => { notify.failure(PAGE_TITLE, e) } }}
      />
      <ConfirmDialog
        id="dlgDeleteUser"
        open={toDelete !== null}
        title="Delete User"
        message="This User Will Be Deleted. This Cannot Be Undone."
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
