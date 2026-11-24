import { useMemo, useState } from 'react'
import { KeyRound, Pencil, UserPlus, UserMinus } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDateTime } from '@app/utilities/dateFormat'
import { useDeactivateUser, useResetUserPassword, useUsers } from '../hooks/useUsers'
import type { PortalUser } from '../types/User.types'
import { USER_ROLE_LOCAL_SUPERIOR, USER_ROLE_OPTIONS, USER_STATUS_OPTIONS, statusText, toUserQuery, userName } from '../utils/userUtils'
import { UserFormModal } from './partials/UserFormModal'

const PAGE_TITLE = 'Users'

/** The dialog state of the page: closed, inviting a Local Superior or editing one. */
type UserDialog = { mode: 'closed' } | { mode: 'add' } | { mode: 'edit'; id: number }

/** The confirmation the page asks for: deactivating a user or resetting the password. */
type UserConfirm = { mode: 'none' } | { mode: 'deactivate'; user: PortalUser } | { mode: 'reset'; user: PortalUser }

/**
 * Users (Provincial only): the portal users of the congregation (`User/GetUsers`): Name, Email, Role, House, Diocese, Status, Last Sign In, paged, sorted
 * and searched on the server, with the Role and Status filters. Invite Local Superior (one house; the API mails the sign-in link), Edit, Reset Password and
 * Deactivate, on Local Superiors only: Acutis manages the Provincials (RC15).
 */
export default function UserListPage() {
  //#region Hooks
  const access = useFeatureAccess(PORTAL_PATHS.users)
  const deactivate = useDeactivateUser()
  const reset = useResetUserPassword()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [role, setRole] = useState<string | null>(null)
  const [active, setActive] = useState<string | null>(null)
  const [dialog, setDialog] = useState<UserDialog>({ mode: 'closed' })
  const [confirm, setConfirm] = useState<UserConfirm>({ mode: 'none' })
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useUsers(toUserQuery(state, role, active))
  //#endregion

  //#region Handlers
  const resetPage = () => { setState({ ...state, pageIndex: 0 }) }

  const handleConfirm = () => {
    if (confirm.mode === 'none') return
    const action = confirm.mode === 'deactivate' ? deactivate : reset
    action.mutate(confirm.user.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setConfirm({ mode: 'none' }) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setConfirm({ mode: 'none' }) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<PortalUser>[]>(() => [
    { id: 'name', header: 'Name', accessorFn: (row) => userName(row) },
    { id: 'email', header: 'Email', accessorKey: 'email' },
    { id: 'role', header: 'Role', accessorFn: (row) => statusText(USER_ROLE_OPTIONS, row.role) },
    { id: 'house', header: 'House', accessorFn: (row) => row.houseName ?? '-' },
    { id: 'diocese', header: 'Diocese', accessorFn: (row) => row.dioceseName ?? '-' },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{row.original.isActive ? 'Active' : 'Inactive'}</Badge>,
    },
    { id: 'lastSignInAt', header: 'Last Sign In', accessorFn: (row) => formatDateTime(row.lastSignInAt) },
    ...(access.canWrite
      ? [actionsColumn<PortalUser>((row) => (row.role === USER_ROLE_LOCAL_SUPERIOR
          ? [
              { key: 'edit', id: 'menuItemEditUser', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setDialog({ mode: 'edit', id: row.id }) } },
              { key: 'reset', id: 'menuItemResetUserPassword', label: 'Reset Password', icon: <Icon as={KeyRound} />, onSelect: () => { setConfirm({ mode: 'reset', user: row }) } },
              ...(row.isActive
                ? [{ key: 'deactivate', id: 'menuItemDeactivateUser', label: 'Deactivate', icon: <Icon as={UserMinus} />, tone: 'danger' as const, onSelect: () => { setConfirm({ mode: 'deactivate', user: row }) } }]
                : []),
            ]
          : []))]
      : []),
  ], [access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? <Button id="btnInviteUser" startIcon={<Icon as={UserPlus} />} onClick={() => { setDialog({ mode: 'add' }) }}>Invite Local Superior</Button> : undefined}
      />
      <FilterBar>
        <Select id="filterUserRole" label="Role" placeholder="All" clearable searchable={false} options={[...USER_ROLE_OPTIONS]} value={role} onChange={(value) => { setRole(value); resetPage() }} />
        <Select id="filterUserStatus" label="Status" placeholder="All" clearable searchable={false} options={[...USER_STATUS_OPTIONS]} value={active} onChange={(value) => { setActive(value); resetPage() }} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblUsers"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name or email..."
        exportFileName="users"
        emptyTitle="No Users Found"
        emptyDescription={access.canWrite ? 'Try a different search, or invite the first local superior.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <Show when={dialog.mode !== 'closed'}>
        <UserFormModal pageTitle={PAGE_TITLE} userId={dialog.mode === 'edit' ? dialog.id : undefined} onClose={() => { setDialog({ mode: 'closed' }) }} />
      </Show>
      <ConfirmDialog
        id={confirm.mode === 'reset' ? 'dlgResetUserPassword' : 'dlgDeactivateUser'}
        open={confirm.mode !== 'none'}
        title={confirm.mode === 'reset' ? 'Reset Password' : 'Deactivate User'}
        message={confirm.mode === 'none'
          ? ''
          : confirm.mode === 'reset'
            ? `Send ${userName(confirm.user)} A Link To Choose A New Password?`
            : `Deactivate ${userName(confirm.user)}? The User Can No Longer Sign In.`}
        confirmLabel={confirm.mode === 'reset' ? 'Reset Password' : 'Deactivate'}
        tone={confirm.mode === 'reset' ? 'primary' : 'danger'}
        loading={deactivate.isPending || reset.isPending}
        onConfirm={handleConfirm}
        onCancel={() => { setConfirm({ mode: 'none' }) }}
      />
    </Stack>
  )
  //#endregion
}
