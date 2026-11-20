import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, SecondaryCard } from '@app/components/ui'
import { useDeleteWorshipRole, useWorshipRoles } from '../../hooks/useWorshipPlanner'
import type { WorshipRole } from '../../types/WorshipPlanner.types'
import { WorshipRoleDialog } from './WorshipRoleDialog'

export interface WorshipRolesCardProps {
  canWrite: boolean
  pageTitle: string
}

/** The Roles tab (legacy `ViewRoles`): the worship roles of the parish, added, renamed and deleted here; a role a team member holds cannot be deleted. */
export function WorshipRolesCard({ canWrite, pageTitle }: WorshipRolesCardProps) {
  //#region Hooks
  const roles = useWorshipRoles()
  const remove = useDeleteWorshipRole()
  //#endregion

  //#region States
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editing, setEditing] = useState<WorshipRole>()
  const [toDelete, setToDelete] = useState<WorshipRole | null>(null)
  //#endregion

  //#region Handlers
  const close = () => { setDialogOpen(false); setEditing(undefined) }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<WorshipRole>[]>(() => [
    { id: 'name', header: 'Role', accessorKey: 'name' },
    { id: 'inUse', header: 'In Use', accessorFn: (row) => (row.inUse ? 'Yes' : 'No') },
    actionsColumn<WorshipRole>((row) => (canWrite
      ? [
          { key: 'edit', id: 'menuItemEditWorshipRole', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row); setDialogOpen(true) } },
          ...(row.inUse
            ? []
            : [{ key: 'delete', id: 'menuItemDeleteWorshipRole', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]),
        ]
      : [])),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={roles.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(roles.error)}</Alert>
      </Show>
      <SecondaryCard title="Roles" actions={canWrite ? <Button size="sm" id="btnAddWorshipRole" startIcon={<Icon as={Plus} />} onClick={() => { setEditing(undefined); setDialogOpen(true) }}>Add Role</Button> : undefined}>
        <DataTable
          level="tertiary"
          id="tblWorshipRoles"
          columns={columns}
          data={roles.data ?? []}
          getRowId={(row) => String(row.id)}
          loading={roles.isLoading || roles.isFetching}
          searchPlaceholder="Search by role"
          exportFileName="worship-roles"
          emptyTitle="No Roles Found"
          emptyDescription={canWrite ? 'Add the roles team members take, such as Lector or Cantor.' : 'No roles are recorded.'}
        />
      </SecondaryCard>
      <Show when={dialogOpen}>
        <WorshipRoleDialog role={editing} pageTitle={pageTitle} onClose={close} />
      </Show>
      <ConfirmDialog
        id="dlgDeleteWorshipRole"
        open={toDelete !== null}
        title="Delete Role"
        message={toDelete ? `${toDelete.name} Will Be Deleted. This Cannot Be Undone.` : ''}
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