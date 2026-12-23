import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2, Video } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, TextLink } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { emptyToUndefined } from '@app/utilities/valueConvert'
import { useDeleteLivestreamEvent, useLivestreamEvents } from '../../hooks/usePrayerContent'
import type { LivestreamEventRow } from '../../types/PrayerContent.types'
import { isAccessDenied, livestreamStage, livestreamWhen, localTimeZoneLabel, type LivestreamStage } from '../../utils/prayerContentUtils'
import { ContentDetailModal } from './ContentDetailModal'
import { LivestreamEventModal } from './LivestreamEventModal'

interface LivestreamEventsSectionProps {
  pageTitle: string
  canWrite: boolean
}

/** The badge of each stage. */
const STAGE: Record<LivestreamStage, { label: string; tone: 'danger' | 'success' | 'neutral' }> = {
  live: { label: 'Live Now', tone: 'danger' },
  upcoming: { label: 'Upcoming', tone: 'success' },
  completed: { label: 'Completed', tone: 'neutral' },
}

/** Livestream Events in one table, newest first, with the stage of each broadcast; View shows the links. */
export function LivestreamEventsSection({ pageTitle, canWrite }: LivestreamEventsSectionProps) {
  //#region Hooks
  const remove = useDeleteLivestreamEvent()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [editing, setEditing] = useState<LivestreamEventRow | null>(null)
  const [adding, setAdding] = useState(false)
  const [toDelete, setToDelete] = useState<LivestreamEventRow | null>(null)
  const [viewing, setViewing] = useState<LivestreamEventRow | null>(null)
  const { data, isLoading, isFetching, error } = useLivestreamEvents({ pageNumber: state.pageIndex + 1, pageSize: state.pageSize, search: emptyToUndefined(state.search), sortBy: 'startsAt', sortDescending: true })
  const timeZone = useMemo(() => localTimeZoneLabel(), [])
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
  const columns = useMemo<ColumnDef<LivestreamEventRow>[]>(() => [
    { id: 'title', header: 'Title', accessorFn: (row) => row.title, enableSorting: false },
    { id: 'date', header: 'Date', accessorFn: (row) => livestreamWhen(row).date, enableSorting: false },
    { id: 'time', header: 'Time', accessorFn: (row) => livestreamWhen(row).time, enableSorting: false },
    { id: 'tag', header: 'Tag', accessorFn: (row) => row.tag || '-', enableSorting: false },
    { id: 'stage', header: 'Status', accessorFn: (row) => STAGE[livestreamStage(row)].label, enableSorting: false, cell: ({ row }) => <Badge tone={STAGE[livestreamStage(row.original)].tone}>{STAGE[livestreamStage(row.original)].label}</Badge> },
    actionsColumn<LivestreamEventRow>((row) => [
      { key: 'view', id: 'menuItemViewLivestreamEvent', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setViewing(row) } },
      ...(canWrite
        ? [
          { key: 'edit', id: 'menuItemEditLivestreamEvent', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row) } },
          { key: 'delete', id: 'menuItemDeleteLivestreamEvent', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
        : []),
    ]),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={!isAccessDenied(error)}>
        <DataTable
          id="tblLivestreamEvents"
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          exportFileName="livestream-events"
          emptyTitle="No Livestream Events"
          emptyDescription="Add the broadcasts members see on the Livestream & Videos tab."
          toolbarActions={canWrite ? <Button id="btnAddLivestreamEvent" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add Event</Button> : undefined}
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </Show>
      {viewing ? (
        <ContentDetailModal
          id="dlgViewLivestreamEvent"
          title={viewing.title}
          description={`Livestream Event (${timeZone})`}
          icon={<Icon as={Video} />}
          onClose={() => { setViewing(null) }}
          facts={[
            { id: 'txtEventDetailStarts', label: 'Starts At', value: formatUtcDateTime(viewing.startsAt) },
            { id: 'txtEventDetailEnds', label: 'Ends At', value: formatUtcDateTime(viewing.endsAt) },
            { id: 'txtEventDetailPresider', label: 'Presider', value: viewing.presider },
            { id: 'txtEventDetailTag', label: 'Tag', value: viewing.tag },
            { id: 'txtEventDetailWhenText', label: 'Upcoming List Text', value: viewing.whenText },
            { id: 'txtEventDetailStreamUrl', label: 'Stream Link', value: viewing.streamUrl ? <TextLink id="lnkEventDetailStreamUrl" href={viewing.streamUrl}>{viewing.streamUrl}</TextLink> : '-' },
            { id: 'txtEventDetailReplayUrl', label: 'Replay Link', value: viewing.replayUrl ? <TextLink id="lnkEventDetailReplayUrl" href={viewing.replayUrl}>{viewing.replayUrl}</TextLink> : '-' },
          ]}
        />
      ) : null}
      {adding ? <LivestreamEventModal pageTitle={pageTitle} row={null} onClose={() => { setAdding(false) }} /> : null}
      {editing ? <LivestreamEventModal pageTitle={pageTitle} row={editing} onClose={() => { setEditing(null) }} /> : null}
      <ConfirmDialog
        id="dlgDeleteLivestreamEvent"
        open={toDelete !== null}
        title="Delete Livestream Event"
        message="Are you sure to delete this livestream event?"
        recordName={toDelete?.title}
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
