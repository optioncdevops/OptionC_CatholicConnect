import { useMemo, useState } from 'react'
import { Trash2 } from 'lucide-react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { idToText } from '@app/utilities/valueConvert'
import { useDeletePendingInvitation, usePendingInvitations } from '../../hooks/useGroups'
import type { GroupInvitation } from '../../types/Group.types'

interface PendingInvitationsTableProps {
  groupId: number
  pageTitle: string
}

/** The pending invitations of e-mails without an account (legacy "View New Members"), for a group admin; a row can be deleted. */
export function PendingInvitationsTable({ groupId, pageTitle }: PendingInvitationsTableProps) {
  //#region Hooks
  const pending = usePendingInvitations(groupId, true)
  const remove = useDeletePendingInvitation()
  //#endregion

  //#region States
  const [toDelete, setToDelete] = useState<GroupInvitation | null>(null)
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate({ groupId, invitationId: toDelete.invitationId }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<GroupInvitation>[]>(() => [
    { id: 'email', header: 'Email', accessorKey: 'email' },
    { id: 'invitedBy', header: 'Invited By', accessorFn: (row) => row.invitedBy || '-' },
    { id: 'invitedOn', header: 'Invited On', accessorFn: (row) => formatDate(row.invitedOn) },
    actionsColumn<GroupInvitation>((row) => [
      { key: 'delete', id: 'menuItemDeletePendingInvitation', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
    ]),
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={pending.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(pending.error)}</Alert>
      </Show>
      <DataTable
        level="secondary"
        id="tblPendingInvitations"
        columns={columns}
        data={pending.data ?? []}
        getRowId={(row) => idToText(row.invitationId)}
        loading={pending.isLoading}
        searchPlaceholder="Search by email..."
        emptyTitle="No Pending Invitations"
      />
      <ConfirmDialog
        id="dlgDeletePendingInvitation"
        open={toDelete !== null}
        title="Delete Invitation"
        message="Do You Want To Delete This Invitation?"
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
