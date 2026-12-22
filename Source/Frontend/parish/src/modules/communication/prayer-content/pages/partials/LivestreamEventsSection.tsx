import { useMemo, useState } from 'react'
import { CalendarCheck, CalendarDays, CircleCheck, Clock, Pencil, Play, Plus, Tag, Trash2, Video } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Grow, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, EmptyState, Icon, IconBadge, IconButton, Skeleton, TertiaryCard, TextLink } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useDeleteLivestreamEvent, useLivestreamEvents } from '../../hooks/usePrayerContent'
import type { LivestreamEventRow } from '../../types/PrayerContent.types'
import { isAccessDenied, livestreamStage, livestreamWhen, localTimeZoneLabel, type LivestreamStage } from '../../utils/prayerContentUtils'
import { ContentDetailModal } from './ContentDetailModal'
import { CONTENT_DEFAULT_PAGE_SIZE, ContentPager } from './ContentPager'
import { LivestreamEventModal } from './LivestreamEventModal'

interface LivestreamEventsSectionProps {
  pageTitle: string
  canWrite: boolean
}

/** The look of each stage: its badge text and tone, and the icon and tint of the tile before the title. */
const STAGE: Record<LivestreamStage, { label: string; tone: 'danger' | 'success' | 'neutral'; icon: typeof Video; tile: 'danger' | 'success' | 'info' }> = {
  live: { label: 'Live Now', tone: 'danger', icon: Video, tile: 'danger' },
  upcoming: { label: 'Upcoming', tone: 'success', icon: CalendarCheck, tile: 'success' },
  completed: { label: 'Completed', tone: 'neutral', icon: CircleCheck, tile: 'info' },
}

/**
 * Livestream Events as one row per broadcast, newest first: a stage tile (Live Now, Upcoming or Completed), the title, the date, the time range and the tag,
 * then View, Edit and Delete; a pager with the row count and the rows per page at the bottom.
 */
export function LivestreamEventsSection({ pageTitle, canWrite }: LivestreamEventsSectionProps) {
  //#region Hooks
  const remove = useDeleteLivestreamEvent()
  //#endregion

  //#region States
  const [pageIndex, setPageIndex] = useState(0)
  const [pageSize, setPageSize] = useState(CONTENT_DEFAULT_PAGE_SIZE)
  const [viewing, setViewing] = useState<LivestreamEventRow | null>(null)
  const [editing, setEditing] = useState<LivestreamEventRow | null>(null)
  const [adding, setAdding] = useState(false)
  const [toDelete, setToDelete] = useState<LivestreamEventRow | null>(null)
  const { data, isLoading, error } = useLivestreamEvents({ pageNumber: pageIndex + 1, pageSize, sortBy: 'startsAt', sortDescending: true })
  const timeZone = useMemo(() => localTimeZoneLabel(), [])
  //#endregion

  //#region Functions
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setToDelete(null)
        if (data?.items.length === 1 && pageIndex > 0) setPageIndex((current) => current - 1)
      },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }

  //#endregion

  //#region Render
  const items = data?.items ?? []
  const total = data?.totalCount ?? 0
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
          actions={canWrite ? <Button id="btnAddLivestreamEvent" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add Event</Button> : undefined}
        >
          <Stack gap={3}>
            <Show when={isLoading}><Skeleton height="lg" /></Show>
            <Show when={!isLoading && !error && items.length === 0}>
              <EmptyState title="No Livestream Events" description="Add the broadcasts members see on the Livestream & Videos tab." icon={<Icon as={Video} />} />
            </Show>
            {items.map((row) => {
              const stage = STAGE[livestreamStage(row)]
              const when = livestreamWhen(row)
              const key = intToText(row.id)
              return (
                <TertiaryCard key={row.id} id={`cardLivestreamEvent${key}`}>
                  <Row gap={4} wrap>
                    <IconBadge icon={<Icon as={stage.icon} />} tone={stage.tile} size="xl" />
                    <Grow>
                      <Stack gap={1}>
                        <Row gap={2} wrap>
                          <Text weight="semibold">{row.title}</Text>
                          <Badge tone={stage.tone}>{stage.label}</Badge>
                        </Row>
                        <Row gap={4} wrap>
                          <Row gap={2}>
                            <Icon as={CalendarDays} size="sm" />
                            <Text size="sm" tone="muted">{when.date}</Text>
                          </Row>
                          <Row gap={2}>
                            <Icon as={Clock} size="sm" />
                            <Text size="sm" tone="muted">{when.time}</Text>
                          </Row>
                          <Show when={Boolean(row.tag)}>
                            <Badge tone="primary"><Icon as={Tag} size="xs" /> {row.tag}</Badge>
                          </Show>
                        </Row>
                      </Stack>
                    </Grow>
                    <Row gap={2}>
                      <Button id={`btnViewLivestreamEvent${key}`} size="sm" variant="outline" startIcon={<Icon as={Play} size="sm" />} onClick={() => { setViewing(row) }}>View</Button>
                      <Show when={canWrite}>
                        <Button id={`btnEditLivestreamEvent${key}`} size="sm" variant="outline" startIcon={<Icon as={Pencil} size="sm" />} onClick={() => { setEditing(row) }}>Edit</Button>
                        <IconButton id={`ibtnDeleteLivestreamEvent${key}`} label={`Delete ${row.title}`} tip="Delete" tone="danger" icon={<Icon as={Trash2} size="sm" />} onClick={() => { setToDelete(row) }} />
                      </Show>
                    </Row>
                  </Row>
                </TertiaryCard>
              )
            })}
            <ContentPager id="pgLivestreamEvents" noun="events" pageIndex={pageIndex} pageSize={pageSize} total={total} onPageChange={setPageIndex} onPageSizeChange={(size) => { setPageSize(size); setPageIndex(0) }} />
          </Stack>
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










