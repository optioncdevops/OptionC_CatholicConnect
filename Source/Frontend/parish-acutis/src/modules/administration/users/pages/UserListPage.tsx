import { useMemo, useState } from 'react'
import { KeyRound, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { flexRender, type ColumnDef } from '@tanstack/react-table'
import { errorMessage, type PageQuery } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { CommonSwitch } from '@app/components/formControls'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, Tooltip } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useSession } from '@app/stores/sessionStore'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { idToText } from '@app/utilities/valueConvert'
import { loadAllUsers, useDeleteUser, useSetUserStatus, useUserList } from '../hooks/useUsers'
import type { UserSummary } from '../types/User.types'
import { USER_PATHS, userFullName } from '../utils/userUtils'
import UserPasswordModal from './partials/UserPasswordModal'

const PAGE_TITLE = 'User Details'

/**
 * The Acutis users (`/user-details`): paged, sorted and searched on the server. The column ids are the sort keys the API
 * whitelists (`name`, `email`, `role`, `status`, `lastLoginOn`); the phone is not sortable. The Status column is a switch that asks before it activates or
 * deactivates the user (read-only without the write right, disabled on the signed-in user's own row and while a change is saving).
 */
export default function UserListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(USER_PATHS.list)
  const remove = useDeleteUser()
  const setStatus = useSetUserStatus()
  const signedInUserId = useSession((state) => state.user?.id)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<UserSummary | null>(null)
  const [toToggle, setToToggle] = useState<UserSummary | null>(null)
  const [passwordUser, setPasswordUser] = useState<UserSummary | undefined>()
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

  /** Activates or deactivates the chosen user: the row shows the new status once the list refetches. */
  const handleConfirmToggle = () => {
    if (!toToggle) return
    setStatus.mutate({ id: toToggle.userId, isActive: !toToggle.isActive }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToToggle(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToToggle(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<UserSummary>[]>(() => {
    const rowActions: ColumnDef<UserSummary> = actionsColumn<UserSummary>((user) => [
      // Edit, Delete, then the other actions (owner order 2026-12-07).
      { key: 'edit', id: 'menuItemEditUser', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(USER_PATHS.edit, { state: { id: user.userId } }) } },
      { key: 'delete', id: 'menuItemDeleteUser', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(user) } },
      { key: 'password', id: 'menuItemChangeUserPassword', label: 'Change Password', icon: <Icon as={KeyRound} />, onSelect: () => { setPasswordUser(user) } },
    ])
    // The active state is a switch in the Actions column (no column of its own): it asks before it flips and is off for the signed-in user's own row.
    const actionsWithStatusSwitch: ColumnDef<UserSummary> = {
      ...rowActions,
      cell: (context) => {
        const user = context.row.original
        const statusText = user.isActive ? 'Active' : 'Inactive'
        return (
          <Row gap={2}>
            <Tooltip content={statusText}>
              <CommonSwitch
                name={`switchUserStatus${idToText(user.userId)}`}
                label={statusText}
                hideLabel
                size="sm"
                checked={user.isActive}
                disabled={setStatus.isPending || idToText(user.userId) === signedInUserId}
                onCheckedChange={() => { setToToggle(user) }}
              />
            </Tooltip>
            {flexRender(rowActions.cell, context)}
          </Row>
        )
      },
    }
    return [
    { id: 'name', header: 'Name', accessorFn: userFullName },
    { id: 'email', header: 'Email', accessorKey: 'email' },
    { id: 'officePhone', header: 'Phone', accessorFn: (user) => user.officePhone ?? '-', enableSorting: false },
    { id: 'role', header: 'Role', accessorFn: (user) => user.roleName },
    { id: 'lastLoginOn', header: 'Last Login', accessorFn: (user) => formatUtcDateTime(user.lastLoginOn) },
    ...(access.canWrite ? [actionsWithStatusSwitch] : []),
    ]
  }, [navigate, access.canWrite, setStatus.isPending, signedInUserId])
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
        id="dlgToggleUserStatus"
        open={toToggle !== null}
        title={toToggle?.isActive ? 'Deactivate User' : 'Activate User'}
        message={toToggle?.isActive ? 'Are you sure to deactivate this User? The user cannot sign in until the account is activated again.' : 'Are you sure to activate this User? The user can sign in again.'}
        confirmLabel={toToggle?.isActive ? 'Deactivate' : 'Activate'}
        tone={toToggle?.isActive ? 'warning' : 'success'}
        loading={setStatus.isPending}
        onConfirm={handleConfirmToggle}
        onCancel={() => { setToToggle(null) }}
      />
      <UserPasswordModal user={passwordUser} pageTitle={PAGE_TITLE} onClose={() => { setPasswordUser(undefined) }} />
      <ConfirmDialog
        id="dlgDeleteUser"
        open={toDelete !== null}
        title="Delete User"
        message="Are you sure to delete this User? This cannot be undone."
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
