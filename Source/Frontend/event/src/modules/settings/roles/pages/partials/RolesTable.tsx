import { useMemo, useState } from 'react'
import { Pencil, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type RowActionItem, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show } from '@app/components/layout'
import { Alert, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteRole, useRoleList } from '../../hooks/useRoles'
import type { OrganizationRole } from '../../types/Role.types'
import { toRoleQuery } from '../../utils/roleUtils'

/** Why a row action is disabled: the tooltip of the greyed icon. Same rules as the API (403 for the Event Manager role and a Read Only role, 409 while staff hold the role). */
const ROLE_REASONS = Object.freeze({
  eventManager: 'The event manager role cannot be changed.',
  readOnly: 'Your role has read-only access.',
  inUse: 'A role that staff still hold cannot be deleted.',
})

export interface RolesTableProps {
  /** False for a Read Only role: Edit and Delete are disabled on every row. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
  /** Opens the dialog of a role (Edit). */
  onOpen: (role: OrganizationRole) => void
}

/**
 * The Roles list: the roles of the organisation, paged, searched (start of the name) and sorted on the server. Every row has the Edit icon (opens the dialog) and the Delete icon (asks first); there is no
 * View icon. Where the API would refuse, the icon is disabled and its tooltip gives the reason: the Event Manager role cannot be changed or deleted, a Read Only role changes nothing, and a role that staff still hold cannot be deleted.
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
    { id: 'userCount', header: 'Users', accessorKey: 'userCount' },
    { id: 'createdDate', header: 'Created', accessorFn: (row) => formatDate(row.createdDate) },
    actionsColumn<OrganizationRole>((row) => {
      // Every row has Edit and Delete; where the API would refuse the action the icon is disabled and its tooltip says why.
      const lockedReason = row.isBuiltIn ? ROLE_REASONS.eventManager : canChange ? undefined : ROLE_REASONS.readOnly
      const deleteReason = lockedReason ?? (row.userCount > 0 ? ROLE_REASONS.inUse : undefined)
      const items: RowActionItem[] = [
        { key: 'edit', id: 'menuItemEditRole', label: 'Edit', icon: <Icon as={Pencil} />, disabled: lockedReason !== undefined, disabledReason: lockedReason, onSelect: () => { onOpen(row) } },
        { key: 'delete', id: 'menuItemDeleteRole', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', disabled: deleteReason !== undefined, disabledReason: deleteReason, onSelect: () => { setToDelete(row) } },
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
        exportFileName="roles"
        emptyTitle="No Roles Found"
        emptyDescription={canChange ? 'Try a different search, or add the first role.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteRole"
        open={toDelete !== null}
        title="Delete Role"
        message="Are you sure to delete this Role? Its page rights are deleted too. This cannot be undone."
        recordName={toDelete?.roleName}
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
