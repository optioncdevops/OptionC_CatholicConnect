import { useMemo, useState } from 'react'
import { Eye, Pencil, Trash2 } from 'lucide-react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show } from '@app/components/layout'
import { Alert, Badge, ConfirmDialog, Icon, type MenuItemDef } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteRole, useRoleList } from '../../hooks/useRoles'
import type { OrganizationRole } from '../../types/Role.types'
import { toRoleQuery } from '../../utils/roleUtils'

export interface RolesTableProps {
  /** False for a Read Only role: the rows only open as View and there is no Delete. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
  /** Opens the dialog of a role (Edit, or View when the role cannot be changed). */
  onOpen: (role: OrganizationRole) => void
}

/**
 * The Roles list: the roles of the organisation, paged, searched (start of the name) and sorted on the server. The row menu opens the dialog (Edit, or View for the built-in
 * Event Manager role and for a Read Only role) and deletes after a confirmation; the built-in role and a role that staff still hold cannot be deleted.
 */
export function RolesTable({ canChange, pageTitle, onOpen }: RolesTableProps) {
  //#region Hooks
  const remove = useDeleteRole()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<OrganizationRole | null>(null)
  const { data, isLoading, isFetching, error } = useRoleList(toRoleQuery(state))
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate(toDelete.roleId, {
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
  const columns = useMemo<ColumnDef<OrganizationRole>[]>(() => [
    { id: 'roleName', header: 'Role Name', accessorKey: 'roleName' },
    {
      id: 'type',
      header: 'Type',
      accessorFn: (row) => (row.isBuiltIn ? 'Built-In' : 'Custom'),
      enableSorting: false,
      cell: ({ row }) => (row.original.isBuiltIn ? <Badge tone="neutral" dot>Built-In</Badge> : <Badge tone="success" dot>Custom</Badge>),
    },
    { id: 'userCount', header: 'Users', accessorKey: 'userCount' },
    { id: 'createdDate', header: 'Created', accessorFn: (row) => formatDate(row.createdDate) },
    actionsColumn<OrganizationRole>((row) => {
      const open = () => { onOpen(row) }
      if (!canChange || row.isBuiltIn) return [{ key: 'view', id: 'menuItemViewRole', label: 'View', icon: <Icon as={Eye} />, onSelect: open }]
      const items: MenuItemDef[] = [
        { key: 'edit', id: 'menuItemEditRole', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: open },
        { key: 'delete', id: 'menuItemDeleteRole', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(row) } },
      ]
      return items
    }),
  ], [canChange, onOpen])
  //#endregion

  //#region Render
  return (
    <>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblRoles"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.roleId)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search By Role Name"
        exportFileName="roles"
        emptyTitle="No Roles Found"
        emptyDescription={canChange ? 'Try a different search, or add the first role.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteRole"
        open={toDelete !== null}
        title="Delete Role"
        message={toDelete ? `The Role ${toDelete.roleName} Will Be Deleted Together With Its Page Rights. This Cannot Be Undone.` : ''}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </>
  )
  //#endregion
}
