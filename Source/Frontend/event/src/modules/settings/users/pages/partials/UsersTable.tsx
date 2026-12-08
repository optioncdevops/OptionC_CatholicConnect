import { useMemo, useState } from 'react'
import { Eye, KeyRound, Pencil, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show } from '@app/components/layout'
import { Alert, Badge, ConfirmDialog, Icon, type MenuItemDef } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteUser, useUserList } from '../../hooks/useUsers'
import type { StaffUser, UserFormState } from '../../types/User.types'
import { toUserQuery } from '../../utils/userUtils'
import { SetPasswordModal } from './SetPasswordModal'

export interface UsersTableProps {
  /** False for a Read Only role: the rows only open as View and there is no Set Password or Delete. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
}

/**
 * The Users list: the staff of the organisation, paged, searched (start of the first name, last name or e-mail) and sorted on the server. The row menu opens the form
 * (Edit, or View for a member of another organisation), opens Set Password and deletes after a confirmation; the signed-in user cannot delete himself and a member of
 * another organisation is read only.
 */
export function UsersTable({ canChange, pageTitle }: UsersTableProps) {
  //#region Hooks
  const navigate = useNavigate()
  const remove = useDeleteUser()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<StaffUser | null>(null)
  const [passwordFor, setPasswordFor] = useState<StaffUser | null>(null)
  const { data, isLoading, isFetching, error } = useUserList(toUserQuery(state))
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate(toDelete.userId, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setToDelete(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StaffUser>[]>(() => [
    { id: 'firstName', header: 'First Name', accessorKey: 'firstName' },
    { id: 'lastName', header: 'Last Name', accessorKey: 'lastName' },
    { id: 'email', header: 'Email', accessorKey: 'email' },
    { id: 'phone', header: 'Phone', accessorKey: 'phone' },
    { id: 'roleName', header: 'Role', accessorKey: 'roleName' },
    { id: 'createdDate', header: 'Created', accessorFn: (row) => formatDate(row.createdDate) },
    {
      id: 'organization',
      header: 'Organization',
      accessorFn: (row) => row.organizationName || (row.isHomeOrganization ? 'Home' : 'Member'),
      enableSorting: false,
      cell: ({ row }) => (row.original.organizationName || (row.original.isHomeOrganization ? <Badge tone="success" dot>Home</Badge> : <Badge tone="neutral" dot>Member</Badge>)),
    },
    actionsColumn<StaffUser>((row) => {
      const formState: UserFormState = { id: row.userId }
      const open = () => { void navigate('/edit-user', { state: formState }) }
      if (!canChange || !row.isHomeOrganization) return [{ key: 'view', id: 'menuItemViewUser', label: 'View', icon: <Icon as={Eye} />, onSelect: open }]
      const items: MenuItemDef[] = [
        { key: 'edit', id: 'menuItemEditUser', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: open },
        // Edit, Delete, then the other actions (owner order 2026-12-07).
        ...(row.isCurrentUser ? [] : [{ key: 'delete', id: 'menuItemDeleteUser', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]),
        { key: 'password', id: 'menuItemSetUserPassword', label: 'Set Password', icon: <Icon as={KeyRound} />, onSelect: () => { setPasswordFor(row) } },
      ]
      return items
    }),
  ], [canChange, navigate])
  //#endregion

  //#region Render
  return (
    <>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblUsers"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.userId)}
        loading={isLoading || isFetching}
        exportFileName="users"
        emptyTitle="No Users Found"
        emptyDescription={canChange ? 'Try a different search, or add the first user.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteUser"
        open={toDelete !== null}
        title="Delete User"
        message="Are you sure to delete this User? The user can no longer sign in. This cannot be undone."
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
      {passwordFor ? <SetPasswordModal key={passwordFor.userId} user={passwordFor} pageTitle={pageTitle} onClose={() => { setPasswordFor(null) }} /> : null}
    </>
  )
  //#endregion
}
