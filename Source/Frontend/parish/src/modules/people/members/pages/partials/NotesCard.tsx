import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteMemberNote, useMemberNotes } from '../../hooks/useMemberNotes'
import type { MemberNote } from '../../types/Member.types'
import { MemberNoteDialog } from './MemberNoteDialog'

export interface NotesCardProps {
  memberId: number
  /** True when the signed-in role may change the notes. */
  canWrite: boolean
  pageTitle: string
}

/** The Notes card of the member form (edit only): the dated notes of the member, latest first, with the add and edit dialog and the delete. */
export function NotesCard({ memberId, canWrite, pageTitle }: NotesCardProps) {
  //#region Hooks
  const notes = useMemberNotes(memberId)
  const remove = useDeleteMemberNote()
  //#endregion

  //#region States
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editId, setEditId] = useState<number>()
  const [toDelete, setToDelete] = useState<MemberNote | null>(null)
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
  const columns = useMemo<ColumnDef<MemberNote>[]>(() => [
    { id: 'noteDate', header: 'Date', accessorFn: (row) => formatDate(row.noteDate) },
    { id: 'title', header: 'Title', accessorFn: (row) => row.title ?? '-' },
    { id: 'notes', header: 'Note', accessorKey: 'notes', enableSorting: false },
    actionsColumn<MemberNote>((row) => [
      ...(canWrite
        ? [
            { key: 'edit', id: 'menuItemEditNote', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditId(row.id); setDialogOpen(true) } },
            { key: 'delete', id: 'menuItemDeleteNote', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : []),
    ]),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={notes.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(notes.error)}</Alert>
      </Show>
      <SecondaryCard
        title="Notes"
        actions={canWrite ? <Button size="sm" id="btnAddMemberNote" startIcon={<Icon as={Plus} />} onClick={() => { setEditId(undefined); setDialogOpen(true) }}>Add Note</Button> : undefined}
      >
        <DataTable level="tertiary"
          id="tblMemberNotes"
          columns={columns}
          data={notes.data ?? []}
          getRowId={(row) => String(row.id)}
          loading={notes.isLoading}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Notes Found"
          emptyDescription={canWrite ? 'Add the first note of the member.' : 'The member has no notes.'}
        />
      </SecondaryCard>
      <Show when={dialogOpen}>
        <MemberNoteDialog memberId={memberId} open={dialogOpen} editId={editId} pageTitle={pageTitle} onClose={() => { setDialogOpen(false); setEditId(undefined) }} />
      </Show>
      <ConfirmDialog
        id="dlgDeleteMemberNote"
        open={toDelete !== null}
        title="Delete Note"
        message="Are you sure to delete this Note? This cannot be undone."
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
