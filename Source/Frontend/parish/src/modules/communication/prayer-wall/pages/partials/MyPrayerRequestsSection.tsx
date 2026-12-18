import { PortalCard } from '@app/components/portal'
import { useState } from 'react'
import { Trash2, X, HandHeart } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack } from '@app/components/layout'
import { ListRow, ListRows } from '@app/components/prayer'
import { Alert, Badge, Button, ConfirmDialog, EmptyState, Icon, Skeleton, type BadgeTone } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useCloseMyPrayerRequest, useDeleteMyPrayerRequest, useMyPrayerRequests } from '../../hooks/usePrayerWall'
import type { MyPrayerRequest } from '../../types/PrayerWall.types'
import { PRAYER_STATUS_ACTIVE, PRAYER_STATUS_DECLINED, PRAYER_STATUS_PENDING, WALL_PAGE_MAX, WALL_PAGE_STEP, requestApprovalNote, toMyRequestsQuery } from '../../utils/prayerWallUtils'

interface MyPrayerRequestsSectionProps {
  pageTitle: string
  canWrite: boolean
}

/** Success for an active request, warning while it waits for approval, danger when it was declined, neutral otherwise. */
const statusTone = (status: number): BadgeTone => (status === PRAYER_STATUS_ACTIVE ? 'success' : status === PRAYER_STATUS_PENDING ? 'warning' : status === PRAYER_STATUS_DECLINED ? 'danger' : 'neutral')

/** The My Prayer Requests card: the signed-in member's requests as a plain list with the date, the audience and the status badge; an active request can be closed. */
export function MyPrayerRequestsSection({ pageTitle, canWrite }: MyPrayerRequestsSectionProps) {
  //#region Hooks
  const close = useCloseMyPrayerRequest()
  const remove = useDeleteMyPrayerRequest()
  //#endregion

  //#region States
  const [pageSize, setPageSize] = useState(WALL_PAGE_STEP)
  const [toClose, setToClose] = useState<MyPrayerRequest | null>(null)
  const [toDelete, setToDelete] = useState<MyPrayerRequest | null>(null)
  const mine = useMyPrayerRequests(toMyRequestsQuery(pageSize))
  //#endregion

  //#region Handlers
  const confirmClose = () => {
    if (!toClose) return
    close.mutate(toClose.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToClose(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToClose(null) },
    })
  }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Render
  const items = mine.data?.items ?? []
  const total = mine.data?.totalCount ?? 0
  return (
    <PortalCard id="cardMyPrayerRequests" icon={<Icon as={HandHeart} size="md" />} title="My Prayer Requests">
      <Stack gap={3}>
        <Show when={mine.error}>
          <Alert tone="danger" title={pageTitle}>{errorMessage(mine.error)}</Alert>
        </Show>
        <Show when={mine.isLoading}>
          <Skeleton height="lg" />
        </Show>
        <Show when={!mine.isLoading && !mine.error && items.length === 0}>
          <EmptyState compact title="No Prayer Requests Yet" description="The requests you submit appear here." />
        </Show>
        <ListRows>
          {items.map((item) => (
            <ListRow
              key={item.id}
              id={`cardMyPrayerRequest${intToText(item.id)}`}
              title={item.prayFor}
              meta={`${formatDate(item.createdAt)} · ${item.audienceName} · ${requestApprovalNote(item.status) === '' ? `${intToText(item.prayedCount)} praying` : requestApprovalNote(item.status)}`}
              aside={(
                <Row gap={2} wrap>
                  <Badge tone={statusTone(item.status)}>{item.statusName}</Badge>
                  <Show when={canWrite && item.status === PRAYER_STATUS_ACTIVE}>
                    <Button id={`btnCloseMyPrayerRequest${intToText(item.id)}`} size="xs" variant="outline" startIcon={<Icon as={X} />} onClick={() => { setToClose(item) }}>Close</Button>
                  </Show>
                  <Show when={canWrite}>
                    <Button id={`btnDeleteMyPrayerRequest${intToText(item.id)}`} size="xs" variant="outline" startIcon={<Icon as={Trash2} />} onClick={() => { setToDelete(item) }}>Delete</Button>
                  </Show>
                </Row>
              )}
            />
          ))}
        </ListRows>
        <Show when={items.length < total && pageSize < WALL_PAGE_MAX}>
          <Button id="btnShowMoreMyPrayerRequests" variant="outline" loading={mine.isFetching} onClick={() => { setPageSize((current) => current + WALL_PAGE_STEP) }}>Show More</Button>
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgCloseMyPrayerRequest"
        open={toClose !== null}
        title="Close Prayer Request"
        message="Are you sure to close this prayer request? It leaves the Prayer Wall."
        recordName={toClose?.prayFor}
        confirmLabel="Close"
        tone="warning"
        loading={close.isPending}
        onConfirm={confirmClose}
        onCancel={() => { setToClose(null) }}
      />
      <ConfirmDialog
        id="dlgDeleteMyPrayerRequest"
        open={toDelete !== null}
        title="Delete Prayer Request"
        message="Are you sure to delete this prayer request? This cannot be undone."
        recordName={toDelete?.prayFor}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </PortalCard>
  )
  //#endregion
}
