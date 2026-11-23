import { useMemo, useState } from 'react'
import { ArrowLeftRight, Eye, ExternalLink, Pencil, Plus, Trash2 } from 'lucide-react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, PageSpinner, type MenuItemDef } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDateTime } from '@app/utilities/dateFormat'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { EventBand, EventMoreMenu } from '@modules/event-context'
import { LiveStreamLockNotice } from '../components/LiveStreamLockNotice'
import { useDeleteLiveStream, useLiveStreamList } from '../hooks/useLiveStreams'
import type { LiveStream, LiveStreamFormState } from '../types/LiveStream.types'
import { eventIdFromQuery } from '../utils/liveStreamUtils'
import { LiveStreamEventPicker } from './partials/LiveStreamEventPicker'

const PAGE_TITLE = 'Live Streaming'

/**
 * Live Streaming: the link-only live streams (a meeting link made in Zoom, Teams or another tool) of one online event of the signed-in user's parish. The
 * event comes from the address (`/live-streaming?eventId=12`); without it the page shows the event picker (searched on the server). The API returns the
 * whole list in one call (at most 50 streams, by start), so the table is client-side. Join opens the link in a new tab. Add, Edit and Delete show only
 * with Write, for an online event that is not Completed; otherwise the row opens the read-only form (View).
 */
export default function LiveStreamListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const access = useFeatureAccess('/live-streaming')
  const remove = useDeleteLiveStream()
  //#endregion

  //#region States
  const eventId = eventIdFromQuery(params.get('eventId'))
  const [toDelete, setToDelete] = useState<LiveStream | null>(null)
  const { data, isLoading, isFetching, error } = useLiveStreamList(eventId ?? 0)
  //#endregion

  //#region Functions
  const canChange = access.canWrite && data !== undefined && !data.isCompleted && data.isOnline
  //#endregion

  //#region Handlers
  const addLiveStream = () => {
    const formState: LiveStreamFormState = { eventId: eventId ?? 0 }
    void navigate('/add-live-stream', { state: formState })
  }

  const confirmDelete = () => {
    if (!toDelete || eventId === undefined) return
    remove.mutate({ eventId, id: toDelete.id }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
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
      const formState: LiveStreamFormState = { eventId: eventId ?? 0, id: row.id }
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
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <EventMoreMenu id="menuLiveStreamMore" items={[{ key: 'chooseEvent', id: 'menuItemChooseAnotherEvent', label: 'Choose Another Event', icon: <Icon as={ArrowLeftRight} />, onSelect: () => { setParams({}) } }]} />
            <Show when={canChange}>
              <Button id="btnAddLiveStream" startIcon={<Icon as={Plus} />} onClick={addLiveStream}>Add Live Stream</Button>
            </Show>
          </Show>
        }
      />
      <Show when={eventId === undefined}>
        <LiveStreamEventPicker pageTitle={PAGE_TITLE} onPick={(id) => { setParams({ eventId: String(id) }) }} />
      </Show>
      <Show when={eventId !== undefined}>
        <Show when={error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
        </Show>
        <Show when={isLoading}>
          <PageSpinner />
        </Show>
        <Show when={data}>
          <EventBand id="txtLiveStreamEventName" eventId={eventId} name={data?.eventName} />
          <Text id="txtLiveStreamTimeZone" tone="muted">{`Times are in the time zone of the event: ${data?.timeZoneId ?? ''}.`}</Text>
          <LiveStreamLockNotice pageTitle={PAGE_TITLE} isCompleted={data?.isCompleted ?? false} isOnline={data?.isOnline ?? true} />
          <DataTable
            id="tblLiveStreams"
            actionsPlacement="end"
            columns={columns}
            data={data?.items ?? []}
            getRowId={(row) => String(row.id)}
            loading={isFetching}
            searchPlaceholder="Search By Title"
            exportFileName="live-streams"
            emptyTitle="No Live Streams Found"
            emptyDescription={canChange ? 'Add the first live stream of this event.' : undefined}
          />
        </Show>
      </Show>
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
    </Stack>
  )
  //#endregion
}
