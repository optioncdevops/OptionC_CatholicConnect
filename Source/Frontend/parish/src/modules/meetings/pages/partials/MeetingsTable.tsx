import { useMemo, useState } from 'react'
import { Pencil, Plus, Printer, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'
import { useDeleteMeeting, useMeetings } from '../../hooks/useMeetings'
import type { MeetingKind, MeetingRow } from '../../types/Meeting.types'
import { toMeetingQuery } from '../../utils/meetingUtils'

export interface MeetingsTableProps {
  kind: MeetingKind
  ministryId: number
  /** The role may write on the ministry page and the ministry is active. */
  canWrite: boolean
  pageTitle: string
}

/**
 * The meetings of one ministry (legacy "Minutes Of Meeting" tab): paged, searched (prefix of the name) and sorted on the server (`startsAt`, latest first by
 * default, `name`), with Add, Edit / View, Print and Delete. Edit and Delete are offered only while the ministry is active and the role may write (the API
 * refuses otherwise too).
 */
export function MeetingsTable({ kind, ministryId, canWrite, pageTitle }: MeetingsTableProps) {
  //#region Hooks
  const navigate = useNavigate()
  const remove = useDeleteMeeting(kind)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<MeetingRow | null>(null)
  const { data, isLoading, isFetching, error } = useMeetings(kind, toMeetingQuery(ministryId, state))
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setToDelete(null)
        if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MeetingRow>[]>(() => [
    { id: 'name', header: 'Meeting Name', accessorKey: 'name' },
    { id: 'startsAt', header: 'Start Date And Time', accessorFn: (row) => formatDateTime(row.startsAt) },
    { id: 'endsAt', header: 'End Date And Time', accessorFn: (row) => formatDateTime(row.endsAt), enableSorting: false },
    { id: 'venue', header: 'Venue', accessorFn: (row) => row.venue ?? '-', enableSorting: false },
    { id: 'attendees', header: 'Attendees', accessorKey: 'attendees', enableSorting: false },
    { id: 'actionItemCount', header: 'Action Items', accessorKey: 'actionItemCount', enableSorting: false },
    { id: 'attachmentCount', header: 'Attachments', accessorKey: 'attachmentCount', enableSorting: false },
    actionsColumn<MeetingRow>((row) => [
      { key: 'edit', id: canWrite ? 'menuItemEditMeeting' : 'menuItemViewMeeting', label: canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-meeting', { state: { kind, ministryId, id: row.id } }) } },
      { key: 'print', id: 'menuItemPrintMeeting', label: 'Print', icon: <Icon as={Printer} />, onSelect: () => { void navigate('/print-meeting', { state: { kind, ministryId, id: row.id } }) } },
      ...(canWrite
        ? [{ key: 'delete', id: 'menuItemDeleteMeeting', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
        : []),
    ]),
  ], [navigate, canWrite, kind, ministryId])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblMeetings"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by meeting name"
        exportFileName="meetings"
        emptyTitle="No Meetings Found"
        emptyDescription={canWrite ? 'Try a different search, or add the first meeting.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        toolbarActions={
          <Show when={canWrite}>
            <Button id="btnAddMeeting" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-meeting', { state: { kind, ministryId } }) }}>Add Meeting</Button>
          </Show>
        }
      />
      <ConfirmDialog
        id="dlgDeleteMeeting"
        open={toDelete !== null}
        title="Delete Meeting"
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
