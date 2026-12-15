import { useCallback, useMemo, useState } from 'react'
import { Eye, Megaphone, Pencil, Plus, Trash2, Video } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, RowActionsMenu, actionsColumn, type RowActionItem, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, TextLink } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useDeleteLivestreamEvent, useGoLiveLivestream, useLivestreamEvents } from '../../hooks/usePrayerContent'
import type { LivestreamEventRow } from '../../types/PrayerContent.types'
import { isAccessDenied, localTimeZoneLabel, toPrayerContentQuery } from '../../utils/prayerContentUtils'
import { ContentDetailModal } from './ContentDetailModal'
import { LivestreamEventModal } from './LivestreamEventModal'

interface LivestreamEventsSectionProps {
  pageTitle: string
  canWrite: boolean
}

/** Livestream Events: Title, Starts At, Ends At, Tag, local time zone display context, stream/replay links in detail/edit, and Notify Subscribers confirmation. */
export function LivestreamEventsSection({ pageTitle, canWrite }: LivestreamEventsSectionProps) {
  //#region Hooks
  const remove = useDeleteLivestreamEvent()
  const notifySubscribers = useGoLiveLivestream()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [viewing, setViewing] = useState<LivestreamEventRow | null>(null)
  const [editing, setEditing] = useState<LivestreamEventRow | null>(null)
  const [adding, setAdding] = useState(false)
  const [toDelete, setToDelete] = useState<LivestreamEventRow | null>(null)
  const [toNotify, setToNotify] = useState<LivestreamEventRow | null>(null)
  const [notifyError, setNotifyError] = useState<string>()
  const { data, isLoading, isFetching, error } = useLivestreamEvents(toPrayerContentQuery(state))
  const timeZone = useMemo(() => localTimeZoneLabel(), [])
  //#endregion

  //#region Functions
  const rowActions = useCallback((row: LivestreamEventRow): RowActionItem[] => [
    { key: 'view', id: 'menuItemViewLivestreamEvent', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setViewing(row) } },
    ...(canWrite
      ? [
          { key: 'edit', id: 'menuItemEditLivestreamEvent', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row) } },
          { key: 'delete', id: 'menuItemDeleteLivestreamEvent', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          { key: 'notify', id: 'menuItemGoLiveLivestreamEvent', label: 'Notify Subscribers', icon: <Icon as={Megaphone} />, menuOnly: true, onSelect: () => { setToNotify(row) } },
        ]
      : []),
  ], [canWrite])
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

  const closeNotify = () => {
    setToNotify(null)
    setNotifyError(undefined)
  }

  const confirmNotify = () => {
    if (!toNotify) return
    setNotifyError(undefined)
    notifySubscribers.mutate(toNotify.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); closeNotify() },
      onError: (e) => { setNotifyError(errorMessage(e)) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<LivestreamEventRow>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'startsAt', header: 'Starts At', accessorFn: (row) => formatUtcDateTime(row.startsAt) },
    { id: 'endsAt', header: 'Ends At', accessorFn: (row) => formatUtcDateTime(row.endsAt), enableSorting: false },
    {
      id: 'tag',
      header: 'Tag',
      accessorFn: (row) => row.tag ?? '-',
      enableSorting: false,
      cell: ({ row }) => (row.original.tag ? <Badge tone="primary">{row.original.tag}</Badge> : <Text tone="muted">-</Text>),
    },
    actionsColumn<LivestreamEventRow>(rowActions, (row) => row.title),
  ], [rowActions])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={!isAccessDenied(error)}>
        <Card
          id="cardLivestreamEvents"
          title="Livestream Events"
          description={`Scheduled broadcasts shown in local time (${timeZone}); stream and replay links appear in View or Edit.`}
          icon={<Icon as={Video} />}
          header="band"
          actions={canWrite ? <Button id="btnAddLivestreamEvent" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add</Button> : undefined}
        >
          <DataTable
            id="tblLivestreamEvents"
            embedded
            columns={columns}
            data={data?.items ?? []}
            getRowId={(row) => String(row.id)}
            onRowClick={(row) => { setViewing(row) }}
            loading={isLoading || isFetching}
            exportFileName="livestream-events"
            emptyTitle="No Livestream Events"
            emptyDescription="Add the broadcasts members see on the Livestream & Videos tab."
            server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
            mobileCard={(row) => (
              <Stack gap={2}>
                <Row justify="between" align="start" gap={2}>
                  <Text weight="semibold">{row.title}</Text>
                  {row.tag ? <Badge tone="primary">{row.tag}</Badge> : null}
                </Row>
                <Stack gap={0}>
                  <Text size="xs" tone="muted">{`Starts: ${formatUtcDateTime(row.startsAt)} (${timeZone})`}</Text>
                  <Text size="xs" tone="muted">{`Ends: ${formatUtcDateTime(row.endsAt)}`}</Text>
                </Stack>
                <Row justify="end">
                  <RowActionsMenu
                    rowDomId={`tblLivestreamEventsRow${intToText(row.id)}`}
                    suffix={intToText(row.id)}
                    rowLabel={row.title}
                    items={rowActions(row)}
                  />
                </Row>
              </Stack>
            )}
          />
        </Card>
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
            {
              id: 'txtEventDetailStreamUrl',
              label: 'Stream Link',
              value: viewing.streamUrl ? <TextLink id="lnkEventDetailStreamUrl" href={viewing.streamUrl}>{viewing.streamUrl}</TextLink> : '-',
            },
            {
              id: 'txtEventDetailReplayUrl',
              label: 'Replay Link',
              value: viewing.replayUrl ? <TextLink id="lnkEventDetailReplayUrl" href={viewing.replayUrl}>{viewing.replayUrl}</TextLink> : '-',
            },
          ]}
        />
      ) : null}
      {adding ? <LivestreamEventModal pageTitle={pageTitle} row={null} onClose={() => { setAdding(false) }} /> : null}
      {editing ? <LivestreamEventModal pageTitle={pageTitle} row={editing} onClose={() => { setEditing(null) }} /> : null}
      <ConfirmDialog
        id="dlgGoLiveLivestreamEvent"
        open={toNotify !== null}
        title="Notify Subscribers"
        message={(
          <Stack gap={2}>
            <Text>Send an in-app bell notification to parishioners who requested a reminder for this livestream event?</Text>
            <Show when={notifyError}>
              <Alert tone="danger" title={pageTitle}>{notifyError}</Alert>
            </Show>
          </Stack>
        )}
        recordName={toNotify?.title}
        confirmLabel="Notify Subscribers"
        tone="primary"
        loading={notifySubscribers.isPending}
        onConfirm={confirmNotify}
        onCancel={closeNotify}
      />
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
