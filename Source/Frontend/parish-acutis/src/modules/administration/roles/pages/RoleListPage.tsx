import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useDeleteRole, useRoleList } from '../hooks/useRoleDetails'
import type { RoleRow } from '../types/Role.types'
import { ROLE_PATHS, toRoleQuery } from '../utils/roleUtils'
import { RoleModal } from './partials/RoleModal'

const PAGE_TITLE = 'Role Details'

/** The dialog is open for an add (no id) or for an edit of one role. */
interface ModalTarget {
  editId?: number
}

/**
 * Role Details: the roles of the Acutis portal, paged, sorted and searched on the server (rule F-14). The sort keys the API whitelists are `name`, `type` and
 * `users`. A system role cannot be renamed or deleted and a role that accounts have cannot be deleted: the page disables the actions from the flags the API sends,
 * and the API enforces both again. The menu and access rights of a role are given on the User Rights page.
 */
export default function RoleListPage() {
  //#region Hooks
  const access = useFeatureAccess(ROLE_PATHS.list)
  const remove = useDeleteRole()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [modal, setModal] = useState<ModalTarget | null>(null)
  const [toDelete, setToDelete] = useState<RoleRow | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useRoleList(toRoleQuery(state))
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate(toDelete.id, {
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
  const columns = useMemo<ColumnDef<RoleRow>[]>(() => [
    { id: 'name', header: 'Role Name', accessorKey: 'name' },
    {
      id: 'type',
      header: 'Type',
      accessorFn: (row) => (row.isSystem ? 'System' : 'Custom'),
      cell: ({ row }) => <Badge tone={row.original.isSystem ? 'info' : 'neutral'}>{row.original.isSystem ? 'System' : 'Custom'}</Badge>,
    },
    { id: 'users', header: 'Users', accessorKey: 'userCount' },
    ...(access.canWrite
      ? [actionsColumn<RoleRow>((row) => [
          { key: 'edit', id: 'menuItemEditRole', label: 'Edit', icon: <Icon as={Pencil} />, disabled: row.isSystem, onSelect: () => { setModal({ editId: row.id }) } },
          { key: 'delete', id: 'menuItemDeleteRole', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', disabled: row.isSystem || row.userCount > 0, onSelect: () => { setToDelete(row) } },
        ])]
      : []),
  ], [access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        description="Add the roles of the portal here, then give each role its menu and access rights on the User Rights page."
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddRole" startIcon={<Icon as={Plus} />} onClick={() => { setModal({}) }}>Add Role</Button>
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblRoles"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        emptyTitle="No Roles Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first role.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <RoleModal open={modal !== null} editId={modal?.editId} pageTitle={PAGE_TITLE} onClose={() => { setModal(null) }} />
      <ConfirmDialog
        id="dlgDeleteRole"
        open={toDelete !== null}
        title="Delete Role"
        message="Are you sure to delete this Role? Its menu rights are deleted too. This cannot be undone."
        recordName={toDelete?.name}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
