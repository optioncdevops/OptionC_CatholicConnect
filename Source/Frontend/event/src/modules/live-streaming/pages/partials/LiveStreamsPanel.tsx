import { useMemo, useState } from 'react'
import { Eye, ExternalLink, Pencil, Plus, Trash2 } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, PageSpinner, PrimaryCard, type MenuItemDef } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDateTime } from '@app/utilities/dateFormat'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { LiveStreamLockNotice } from '../../components/LiveStreamLockNotice'
import { useDeleteLiveStream, useLiveStreamList } from '../../hooks/useLiveStreams'
import type { LiveStream, LiveStreamFormState } from '../../types/LiveStream.types'

export interface LiveStreamsPanelProps {
  /** The event whose live streams are shown. */
  eventId: number
  /** The title of the page the panel sits on: the title of every toast and alert (rule F-11). */
  pageTitle: string
}

/**
 * The Live Streaming section of the Photos And Live Streaming page: the link-only live streams (a meeting link made in Zoom, Teams or another tool) of one online event.
 * The API returns the whole list in one call (at most 50 streams, by start), so the table is client-side. Join opens the link in a new tab. Add, Edit and Delete show only with
 * Write, for an online event that is not Completed; otherwise the row opens the read-only form (View).
 */
export function LiveStreamsPanel({ eventId, pageTitle }: LiveStreamsPanelProps) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/live-streaming')
  const remove = useDeleteLiveStream()
  //#endregion

  //#region States
  const [toDelete, setToDelete] = useState<LiveStream | null>(null)
  const { data, isLoading, isFetching, error } = useLiveStreamList(eventId)
  //#endregion

  //#region Functions
  const canChange = access.canWrite && data !== undefined && !data.isCompleted && data.isOnline
  //#endregion

  //#region Handlers
  const addLiveStream = () => {
    const formState: LiveStreamFormState = { eventId }
    void navigate('/add-live-stream', { state: formState })
  }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate({ eventId, id: toDelete.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<LiveStream>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'startsAt', header: 'Starts', accessorFn: (row) => formatDateTime(row.startsAt) },
    { id: 'endsAt', header: 'Ends', accessorFn: (row) => formatDateTime(row.endsAt) },
    { id: 'meetingId', header: 'Meeting Id', accessorFn: (row) => row.meetingId ?? '', enableSorting: false },
    {
      id: 'joinUrl',
      header: 'Join Link',
      accessorKey: 'joinUrl',
      enableSorting: false,
      cell: ({ row }) => (row.original.joinUrl === ''
        ? '-'
        : <Button id={`btnOpenJoinLink${String(row.original.id)}`} size="sm" variant="ghost" endIcon={<Icon as={ExternalLink} />} onClick={() => { openInNewTab(row.original.joinUrl) }}>Open Link</Button>),
    },
    { id: 'createdAt', header: 'Created', accessorFn: (row) => formatDateTime(row.createdAt) },
    actionsColumn<LiveStream>((row) => {
      const formState: LiveStreamFormState = { eventId, id: row.id }
      const items: MenuItemDef[] = row.joinUrl === ''
        ? []
        : [{ key: 'join', id: 'menuItemJoinLiveStream', label: 'Join', icon: <Icon as={ExternalLink} />, onSelect: () => { openInNewTab(row.joinUrl) } }]
      if (canChange) {
        items.push({ key: 'edit', id: 'menuItemEditLiveStream', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-live-stream', { state: formState }) } })
        items.push({ key: 'delete', id: 'menuItemDeleteLiveStream', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(row) } })
      } else {
        items.push({ key: 'view', id: 'menuItemViewLiveStream', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/edit-live-stream', { state: formState }) } })
      }
      return items
    }),
  ], [eventId, canChange, navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={isLoading}>
        <PageSpinner />
      </Show>
      <Show when={data}>
        <Text id="txtLiveStreamTimeZone" tone="muted">{`Times are in the time zone of the event: ${data?.timeZoneId ?? ''}.`}</Text>
        <LiveStreamLockNotice pageTitle={pageTitle} isCompleted={data?.isCompleted ?? false} isOnline={data?.isOnline ?? true} />
      </Show>
      <PrimaryCard
        id="sectionLiveStreams"
        title="Live Streaming"
        actions={
          <Show when={canChange}>
            <Button id="btnAddLiveStream" startIcon={<Icon as={Plus} />} onClick={addLiveStream}>Add Live Stream</Button>
          </Show>
        }
        flush
      >
        <DataTable
          id="tblLiveStreams"
          embedded
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isFetching}
          searchPlaceholder="Search By Title"
          exportFileName="live-streams"
          emptyTitle="No Live Streams Found"
          emptyDescription={canChange ? 'Add the first live stream of this event.' : undefined}
        />
        <ConfirmDialog
          id="dlgDeleteLiveStream"
          open={toDelete !== null}
          title="Delete Live Stream"
          message={toDelete ? `The Live Stream ${toDelete.title} Will Be Deleted. This Cannot Be Undone.` : ''}
          confirmLabel="Delete"
          tone="danger"
          loading={remove.isPending}
          onConfirm={confirmDelete}
          onCancel={() => { setToDelete(null) }}
        />
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
