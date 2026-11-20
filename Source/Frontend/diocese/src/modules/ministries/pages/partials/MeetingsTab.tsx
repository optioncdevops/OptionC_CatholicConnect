import { useCallback, useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, SecondaryCard } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'
import { useDeleteMeeting, useMeetingList } from '../../hooks/useMeetings'
import type { MeetingSummary } from '../../types/Meeting.types'
import type { ActivityOwnerConfig } from '../../utils/activityUtils'
import { MEETING_PATHS } from '../../utils/meetingUtils'
import { toMinistryQuery } from '../../utils/ministryUtils'

export interface MeetingsTabProps {
  owner: ActivityOwnerConfig
  ownerId: number
  /** The title of the owner's page, used for the toasts. */
  pageTitle: string
  canWrite: boolean
  /** The ministry is active: an inactive body takes no new minutes (the server refuses it as well). */
  ownerIsActive: boolean
}

/**
 * The Minutes Of Meeting tab of a ministry body (legacy "Minutes Of Meeting" tab): the meetings of the body, paged, sorted and searched on the server. View opens the read-only
 * detail with the print button, add and edit open the meeting form page (the ministry and the id in the router state); a delete asks first and answers with the API's message.
 */
export function MeetingsTab({ owner, ownerId, pageTitle, canWrite, ownerIsActive }: MeetingsTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const remove = useDeleteMeeting(owner)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<MeetingSummary | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useMeetingList(owner, ownerId, toMinistryQuery(state))
  const openMeeting = useCallback((path: string, id?: number) => { void navigate(path, { state: { owner: owner.key, ownerId, id } }) }, [navigate, owner.key, ownerId])
  //#endregion

  //#region Handlers
  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MeetingSummary>[]>(() => [
    { id: 'name', header: 'Meeting', accessorKey: 'name' },
    { id: 'startsAt', header: 'Date And Time', accessorFn: (meeting) => formatDateTime(meeting.startsAt) },
    { id: 'venue', header: 'Venue', accessorFn: (meeting) => meeting.venue ?? '-', enableSorting: false },
    { id: 'attendees', header: 'Attendees', accessorKey: 'attendees', enableSorting: false, meta: { align: 'right' } },
    { id: 'actionItemCount', header: 'Action Items', accessorKey: 'actionItemCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'attachmentCount', header: 'Attachments', accessorKey: 'attachmentCount', enableSorting: false, meta: { align: 'right' } },
    actionsColumn<MeetingSummary>((meeting) => [
      { key: 'view', id: `menuItemView${owner.label}Meeting`, label: 'View', icon: <Icon as={Eye} />, onSelect: () => { openMeeting(MEETING_PATHS.view, meeting.id) } },
      ...(canWrite
        ? [
            { key: 'edit', id: `menuItemEdit${owner.label}Meeting`, label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { openMeeting(MEETING_PATHS.edit, meeting.id) } },
            { key: 'delete', id: `menuItemDelete${owner.label}Meeting`, label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(meeting) } },
          ]
        : []),
    ]),
  ], [canWrite, openMeeting, owner.label])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <SecondaryCard title="Meetings" actions={canWrite ? <Button size="sm" id={`btnAdd${owner.label}Meeting`} startIcon={<Icon as={Plus} />} disabled={!ownerIsActive} onClick={() => { openMeeting(MEETING_PATHS.add) }}>Add Meeting</Button> : undefined}>
        <DataTable level="tertiary"
          id={`tbl${owner.label}Meetings`}
          columns={columns}
          data={data?.items ?? []}
          getRowId={(meeting) => String(meeting.id)}
          loading={isLoading || isFetching}
          searchPlaceholder="Search by meeting..."
          columnMenu={false}
          emptyTitle="No Meetings Found"
          emptyDescription={canWrite ? 'Try a different search, or add the first meeting.' : 'Try a different search.'}
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </SecondaryCard>
      <Show when={canWrite}>
        <Show when={!ownerIsActive}>
          <Text id={`txt${owner.label}MeetingInactiveHint`} tone="muted">An inactive {owner.noun} cannot get new minutes. Set the status to Active first.</Text>
        </Show>
      </Show>
      <ConfirmDialog
        id={`dlgDelete${owner.label}Meeting`}
        open={toDelete !== null}
        title="Delete Meeting"
        message={`Delete ${toDelete?.name ?? 'This Meeting'}? This Cannot Be Undone.`}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={handleConfirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
