import { useState } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { Check, EyeOff, HandHeart, Trash2, Undo2 } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterAction, FilterBar, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { PillButton, WallCard } from '@app/components/prayer'
import { Alert, Badge, type BadgeTone, Button, ConfirmDialog, EmptyState, Icon, Skeleton } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { intToText } from '@app/utilities/valueConvert'
import { useDeletePrayerRequest, useUpdatePrayerRequestStatus } from '../../../prayer-requests/hooks/usePrayerRequests'
import { PRAYER_STATUS } from '../../../prayer-requests/utils/prayerRequestUtils'
import { prayerWallKeys, useDeleteMyPrayerRequest, useMyPrayerRequests, usePrayerWall, usePrayerWallSummary, usePrayForRequest } from '../../hooks/usePrayerWall'
import type { MyPrayerRequest, PrayerWallRow } from '../../types/PrayerWall.types'
import { PRAYER_AUDIENCE, PRAYER_CATEGORY, PRAYER_STATUS_DECLINED, PRAYER_STATUS_HIDDEN, PRAYER_STATUS_PENDING, WALL_CHIPS, requestApprovalNote, WALL_PAGE_MAX, WALL_PAGE_STEP, postedLabel, toMyRequestsQuery, toWallQuery } from '../../utils/prayerWallUtils'

interface PrayerWallSectionProps {
  pageTitle: string
  canWrite: boolean
}

/** Thanksgiving is green, Healing blue and every other category violet, as in the prototype. */
const categoryTone = (category: number): BadgeTone =>
  category === PRAYER_CATEGORY.thanksgiving ? 'success' : category === PRAYER_CATEGORY.healing ? 'info' : 'primary'

/** The Prayer Wall card: the intentions and prayers offered, the category pills, the intention cards with their I Prayed pill and Show More. */
export function PrayerWallSection({ pageTitle, canWrite }: PrayerWallSectionProps) {
  //#region Hooks
  const pray = usePrayForRequest()
  const remove = useDeleteMyPrayerRequest()
  const moderation = useFeatureAccess('/prayer-requests')
  const client = useQueryClient()
  const hide = useUpdatePrayerRequestStatus()
  const removeAny = useDeletePrayerRequest()
  //#endregion

  //#region States
  const [category, setCategory] = useState<number>()
  const [pageSize, setPageSize] = useState(WALL_PAGE_STEP)
  const [prayingId, setPrayingId] = useState<number>()
  const [toDelete, setToDelete] = useState<PrayerWallRow | null>(null)
  const [toHide, setToHide] = useState<PrayerWallRow | null>(null)
  const [toRemove, setToRemove] = useState<PrayerWallRow | null>(null)
  const [toDeletePending, setToDeletePending] = useState<MyPrayerRequest | null>(null)
  const mine = useMyPrayerRequests(toMyRequestsQuery(WALL_PAGE_STEP))
  const wall = usePrayerWall(toWallQuery(category, pageSize))
  const summary = usePrayerWallSummary()
  //#endregion

  //#region Handlers
  const chooseCategory = (next: number | undefined) => {
    setCategory(next)
    setPageSize(WALL_PAGE_STEP)
  }

  const offerPrayer = (id: number) => {
    setPrayingId(id)
    pray.mutate(id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setPrayingId(undefined) },
      onError: (e) => { notify.failure(pageTitle, e); setPrayingId(undefined) },
    })
  }

  const confirmDeletePending = () => {
    if (!toDeletePending) return
    remove.mutate(toDeletePending.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDeletePending(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDeletePending(null) },
    })
  }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }

  const refreshWall = () => client.invalidateQueries({ queryKey: prayerWallKeys.all })

  const confirmHide = () => {
    if (!toHide) return
    hide.mutate({ id: toHide.id, status: PRAYER_STATUS.hidden }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToHide(null); void refreshWall() },
      onError: (e) => { notify.failure(pageTitle, e); setToHide(null) },
    })
  }

  const confirmRemove = () => {
    if (!toRemove) return
    removeAny.mutate(toRemove.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToRemove(null); void refreshWall() },
      onError: (e) => { notify.failure(pageTitle, e); setToRemove(null) },
    })
  }
  //#endregion

  //#region Render
  const items = wall.data?.items ?? []
  // The member's own wall requests that are not on the wall (waiting for approval, hidden or declined) show here too, first, with their status badge; only the owner sees them.
  const pending = (mine.data?.items ?? []).filter((r) => (r.status === PRAYER_STATUS_PENDING || r.status === PRAYER_STATUS_HIDDEN || r.status === PRAYER_STATUS_DECLINED) && r.audience === PRAYER_AUDIENCE.wall && (category === undefined || r.category === category))
  const total = wall.data?.totalCount ?? 0
  const description = summary.data
    ? `${intToText(summary.data.intentionCount)} ${summary.data.intentionCount === 1 ? 'intention' : 'intentions'} · ${intToText(summary.data.prayerCount)} ${summary.data.prayerCount === 1 ? 'prayer' : 'prayers'} offered`
    : undefined
  return (
    <Card id="cardPrayerWall" title="Prayer Wall" actions={description ? <Text size="sm" weight="semibold" tone="muted">{description}</Text> : undefined} icon={<Icon as={HandHeart} />} header="line">
      <Stack gap={4}>
        <FilterBar fit tight>
          <Select id="filterPrayerWallCategory" label="Category" placeholder="All Categories" value={category === undefined ? '' : intToText(category)} onChange={(value) => { chooseCategory(value ? Number(value) : undefined) }} options={WALL_CHIPS.filter((chip) => chip.category !== undefined).map((chip) => ({ value: intToText(chip.category ?? 0), label: chip.label }))} />
          <FilterAction>
            <Button id="btnResetPrayerWallFilters" variant="outline" startIcon={<Icon as={Undo2} />} disabled={category === undefined} onClick={() => { chooseCategory(undefined) }}>Reset Filters</Button>
          </FilterAction>
        </FilterBar>
        <Show when={wall.error}>
          <Alert tone="danger" title={pageTitle}>{errorMessage(wall.error)}</Alert>
        </Show>
        <Show when={wall.isLoading}>
          <Grid cols={2} gap={3}>
            <Skeleton height="lg" />
            <Skeleton height="lg" />
          </Grid>
        </Show>
        <Show when={!wall.isLoading && !wall.error && items.length === 0 && pending.length === 0}>
          <EmptyState title="No Intentions Yet" description="There are no prayer intentions in this category." icon={<Icon as={HandHeart} />} />
        </Show>
        <Grid cols={2} gap={3}>
          {pending.map((item) => (
            <WallCard
              key={`pending${intToText(item.id)}`}
              id={`cardPendingPrayerIntention${intToText(item.id)}`}
              badge={<Row gap={2} align="center" wrap><Badge tone={categoryTone(item.category)}>{item.categoryName}</Badge><Badge tone={item.status === PRAYER_STATUS_PENDING ? 'warning' : item.status === PRAYER_STATUS_DECLINED ? 'danger' : 'neutral'}>{item.statusName}</Badge></Row>}
              text={item.intention !== '' ? item.intention : item.prayFor}
              meta={requestApprovalNote(item.status)}
              count=""
              action={canWrite ? <Button id={`btnDeletePendingPrayerIntention${intToText(item.id)}`} size="xs" variant="outline" startIcon={<Icon as={Trash2} />} onClick={() => { setToDeletePending(item) }}>Delete</Button> : undefined}
            />
          ))}
          {items.map((item) => (
            <WallCard
              key={item.id}
              id={`cardPrayerIntention${intToText(item.id)}`}
              badge={<Badge tone={categoryTone(item.category)}>{item.categoryName}</Badge>}
              text={item.intention !== '' ? item.intention : item.prayFor}
              meta={`${item.postedBy} · ${postedLabel(item.postedAt)}`}
              count={`${intToText(item.prayedCount)} praying`}
              action={(
                <Row gap={2} align="center" wrap>
                  {item.isMine ? (
                    canWrite ? (
                      <Button id={`btnDeletePrayerIntention${intToText(item.id)}`} size="xs" variant="outline" startIcon={<Icon as={Trash2} />} onClick={() => { setToDelete(item) }}>Delete</Button>
                    ) : <Badge tone="neutral">Your request</Badge>
                  ) : (
                    <PillButton
                      id={`btnPrayed${intToText(item.id)}`}
                      kind="action"
                      pressed={item.hasPrayed}
                      disabled={!canWrite || prayingId === item.id}
                      icon={<Icon as={item.hasPrayed ? Check : HandHeart} />}
                      onClick={() => { offerPrayer(item.id) }}
                    >
                      {item.hasPrayed ? 'Prayed' : 'I Prayed'}
                    </PillButton>
                  )}
                  <Show when={moderation.canWrite && !item.isMine}>
                    <Button id={`btnHidePrayerIntention${intToText(item.id)}`} size="xs" variant="outline" startIcon={<Icon as={EyeOff} />} onClick={() => { setToHide(item) }}>Hide</Button>
                    <Button id={`btnRemovePrayerIntention${intToText(item.id)}`} size="xs" variant="outline" startIcon={<Icon as={Trash2} />} onClick={() => { setToRemove(item) }}>Delete</Button>
                  </Show>
                </Row>
              )}
            />
          ))}
        </Grid>
        <Show when={items.length < total && pageSize < WALL_PAGE_MAX}>
          <Button id="btnShowMorePrayers" variant="outline" loading={wall.isFetching} onClick={() => { setPageSize((current) => current + WALL_PAGE_STEP) }}>Show More</Button>
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgDeletePrayerIntention"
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
      <ConfirmDialog
        id="dlgDeletePendingPrayerIntention"
        open={toDeletePending !== null}
        title="Delete Prayer Request"
        message="Are you sure to delete this prayer request? This cannot be undone."
        recordName={toDeletePending?.prayFor}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDeletePending}
        onCancel={() => { setToDeletePending(null) }}
      />
      <ConfirmDialog
        id="dlgHidePrayerIntention"
        open={toHide !== null}
        title="Hide Prayer Request"
        message="This hides the prayer request from the prayer wall. Members will no longer see it."
        recordName={toHide?.prayFor}
        confirmLabel="Hide"
        tone="danger"
        loading={hide.isPending}
        onConfirm={confirmHide}
        onCancel={() => { setToHide(null) }}
      />
      <ConfirmDialog
        id="dlgRemovePrayerIntention"
        open={toRemove !== null}
        title="Delete Prayer Request"
        message="Are you sure to delete this prayer request? This cannot be undone."
        recordName={toRemove?.prayFor}
        confirmLabel="Delete"
        tone="danger"
        loading={removeAny.isPending}
        onConfirm={confirmRemove}
        onCancel={() => { setToRemove(null) }}
      />
    </Card>
  )
  //#endregion
}
