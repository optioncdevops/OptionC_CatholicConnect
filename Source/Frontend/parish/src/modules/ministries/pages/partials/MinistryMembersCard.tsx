import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteMinistryMember, useMinistryMembers } from '../../hooks/useMinistryMembers'
import type { MinistryKind, MinistryMember } from '../../types/Ministry.types'
import { memberStatusText, memberStatusTone } from '../../utils/ministryUtils'
import { MinistryMemberDialog } from './MinistryMemberDialog'

export interface MinistryMembersCardProps {
  kind: MinistryKind
  ministryId: number
  /** The stored establishment date of the ministry (`yyyy-MM-dd`): the date of joining cannot be earlier. */
  establishedOn: string
  /** The role may write and the stored ministry is active. */
  canWrite: boolean
  /** True when an office bearer edits from Groups (P64): the Groups actions are called. */
  viaGroups?: boolean
  pageTitle: string
}

/** The Members card of the ministry form (edit only): the members, the active first, with the add and edit dialog and the removal. */
export function MinistryMembersCard({ kind, ministryId, establishedOn, canWrite, viaGroups = false, pageTitle }: MinistryMembersCardProps) {
  //#region Hooks
  const members = useMinistryMembers(kind, ministryId, viaGroups)
  const remove = useDeleteMinistryMember(kind, viaGroups)
  //#endregion

  //#region States
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editId, setEditId] = useState<number>()
  const [toDelete, setToDelete] = useState<MinistryMember | null>(null)
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MinistryMember>[]>(() => [
    { id: 'member', header: 'Member', accessorKey: 'personName', enableSorting: false },
    { id: 'memberType', header: 'Member Type', accessorKey: 'personTypeName', enableSorting: false },
    { id: 'role', header: 'Role', accessorKey: 'managementRoleName', enableSorting: false },
    { id: 'dateFrom', header: 'Date Of Joining', accessorFn: (row) => formatDate(row.dateFrom), enableSorting: false },
    { id: 'dateTo', header: 'Date Of Exit', accessorFn: (row) => (row.dateTo ? formatDate(row.dateTo) : '-'), enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => memberStatusText(row.status), enableSorting: false, cell: ({ row }) => (
      <Badge tone={memberStatusTone(row.original.status)} dot>{memberStatusText(row.original.status)}</Badge>
    ) },
    actionsColumn<MinistryMember>((row) => (canWrite
      ? [
          { key: 'edit', id: 'menuItemEditMember', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditId(row.id); setDialogOpen(true) } },
          { key: 'delete', id: 'menuItemDeleteMember', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
      : [])),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={members.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(members.error)}</Alert>
      </Show>
      <SecondaryCard
        id="cardMinistryMembers"
        actions={canWrite ? <Button size="sm" id="btnAddMember" startIcon={<Icon as={Plus} />} onClick={() => { setEditId(undefined); setDialogOpen(true) }}>Add Member</Button> : undefined}
      >
        <DataTable level="tertiary"
          id="tblMinistryMembers"
          columns={columns}
          data={members.data ?? []}
          getRowId={(row) => String(row.id)}
          loading={members.isLoading || members.isFetching}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Members Found"
          emptyDescription={canWrite ? 'Add the members and their roles.' : 'No members are listed.'}
        />
      </SecondaryCard>
      <Show when={dialogOpen}>
        <MinistryMemberDialog kind={kind} ministryId={ministryId} establishedOn={establishedOn} open={dialogOpen} editId={editId} viaGroups={viaGroups} pageTitle={pageTitle} onClose={() => { setDialogOpen(false); setEditId(undefined) }} />
      </Show>
      <ConfirmDialog
        id="dlgDeleteMember"
        open={toDelete !== null}
        title="Delete Member"
        message={toDelete ? `${toDelete.personName} Will Be Removed From ${toDelete.managementRoleName}.` : ''}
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
