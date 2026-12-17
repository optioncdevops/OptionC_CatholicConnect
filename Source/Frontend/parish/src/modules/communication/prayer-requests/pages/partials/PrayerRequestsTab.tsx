import { useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Check, EyeOff, HandHeart, ShieldCheck, Trash2, Undo2, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { InputField, Select } from '@app/components/formControls'
import { FilterAction, FilterBar, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { PillButton, WallCard } from '@app/components/prayer'
import { Alert, Badge, Button, ConfirmDialog, EmptyState, Icon, Skeleton, type BadgeTone } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { usePrayForRequest } from '../../../prayer-wall/hooks/usePrayerWall'
import { prayerRequestKeys, useDeletePrayerRequest, usePrayerRequests, useUpdatePrayerRequestStatus } from '../../hooks/usePrayerRequests'
import type { PrayerRequestRow } from '../../types/PrayerRequest.types'
import { CATEGORY_OPTIONS, INITIAL_PRAYER_FILTERS, PRAYER_STATUS, STATUS_OPTIONS, toPrayerRequestQuery, type PrayerRequestFilters } from '../../utils/prayerRequestUtils'

interface PrayerRequestsTabProps {
  pageTitle: string
  canWrite: boolean
}

/** The first page of the list and how much Show More adds; the API maximum is 100, so the list stops at 50 requests. */
const PAGE_STEP = 10
const PAGE_MAX = 50

/** Thanksgiving is green, Healing blue and every other category violet, as on the member wall. */
const categoryTone = (category: number): BadgeTone => (category === 4 ? 'success' : category === 1 ? 'info' : 'primary')

/** Warning while a request waits for approval, danger when it was declined, neutral for closed and hidden; an active request needs no badge. */
const statusTone = (status: number): BadgeTone => (status === PRAYER_STATUS.pending ? 'warning' : status === PRAYER_STATUS.declined ? 'danger' : 'neutral')

/**
 * Staff Prayer Requests queue, drawn exactly like the member prayer wall: category and status pills and a grid of intention cards with the category, the audience and date, the prayers offered and the actions.
 * A request for the parish wall waits here as Pending Approval: the notice above the cards counts them and opens them, and each card has Approve (it goes on the wall) and Decline (the member sees Declined).
 * An active request can also be hidden or deleted. The requester's name and contact details stay out of the cards.
 */
export function PrayerRequestsTab({ pageTitle, canWrite }: PrayerRequestsTabProps) {
  //#region Hooks
  const remove = useDeletePrayerRequest()
  const setStatus = useUpdatePrayerRequestStatus()
  const pray = usePrayForRequest()
  const client = useQueryClient()
  //#endregion

  //#region States
  const [pageSize, setPageSize] = useState(PAGE_STEP)
  const [filters, setFilters] = useState<PrayerRequestFilters>(INITIAL_PRAYER_FILTERS)
  const [searchText, setSearchText] = useState('')
  const search = useDebounce(searchText, appConfig.searchDebounceMs)
  const [toDelete, setToDelete] = useState<PrayerRequestRow | null>(null)
  const [toDecline, setToDecline] = useState<PrayerRequestRow | null>(null)
  const [toHide, setToHide] = useState<PrayerRequestRow | null>(null)
  const { data, isLoading, isFetching, error } = usePrayerRequests(toPrayerRequestQuery({ ...INITIAL_TABLE_STATE, pageSize, search }, filters))
  const pending = usePrayerRequests(toPrayerRequestQuery({ ...INITIAL_TABLE_STATE, pageSize: 1 }, { ...INITIAL_PRAYER_FILTERS, status: String(PRAYER_STATUS.pending) }))
  //#endregion

  //#region Handlers
  const changeFilter = (name: keyof PrayerRequestFilters, value: string | null) => {
    setFilters((current) => ({ ...current, [name]: value ?? '' }))
    setPageSize(PAGE_STEP)
  }

  const offerPrayer = (id: number) => {
    pray.mutate(id, {
      onSuccess: (result) => { notify.result(pageTitle, result); void client.invalidateQueries({ queryKey: prayerRequestKeys.all }) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const changeStatus = (row: PrayerRequestRow, status: number, done?: () => void) => {
    setStatus.mutate({ id: row.id, status }, {
      onSuccess: (result) => { notify.result(pageTitle, result); done?.() },
      onError: (e) => { notify.failure(pageTitle, e); done?.() },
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
  const items = data?.items ?? []
  const total = data?.totalCount ?? 0
  const category = filters.category === '' ? undefined : filters.category
  const status = filters.status === '' ? undefined : filters.status
  const waiting = pending.data?.totalCount ?? 0
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={waiting > 0 && status !== String(PRAYER_STATUS.pending)}>
        <Alert id="txtPrayerRequestsWaiting" tone="warning" title="Requests Waiting For Approval">
          <Row gap={3} align="center" wrap>
            <Text>{`${intToText(waiting)} ${waiting === 1 ? 'prayer request is' : 'prayer requests are'} waiting for you. Members see them on the Prayer Wall only after you approve them.`}</Text>
            <Button id="btnReviewPendingPrayerRequests" size="xs" variant="outline" onClick={() => { changeFilter('status', String(PRAYER_STATUS.pending)) }}>Review Now</Button>
          </Row>
        </Alert>
      </Show>
      <Card
        id="cardPrayerRequests"
        title="Prayer Requests"
        actions={total === 0 ? undefined : <Text size="sm" weight="semibold" tone="muted">{`${intToText(total)} ${total === 1 ? 'request' : 'requests'}`}</Text>}
        icon={<Icon as={ShieldCheck} />}
        header="line"
      >
        <Stack gap={4}>
          <FilterBar fit tight>
            <Select id="filterPrayerCategory" label="Category" placeholder="All Categories" value={filters.category} onChange={(value) => { changeFilter('category', value) }} options={CATEGORY_OPTIONS} />
            <Select id="filterPrayerStatus" label="Status" placeholder="All Statuses" value={filters.status} onChange={(value) => { changeFilter('status', value) }} options={STATUS_OPTIONS.map((option) => (option.value === String(PRAYER_STATUS.pending) && waiting > 0 ? { ...option, label: `${option.label} (${intToText(waiting)})` } : option))} />
            <InputField id="txtPrayerRequestSearch" label="Search" placeholder="Search Prayer Requests..." value={searchText} onChange={(e) => { setSearchText(e.target.value); setPageSize(PAGE_STEP) }} />
            <FilterAction>
              <Button id="btnClearPrayerFilters" variant="outline" startIcon={<Icon as={Undo2} />} disabled={category === undefined && status === undefined && searchText === ''} onClick={() => { setFilters(INITIAL_PRAYER_FILTERS); setSearchText(''); setPageSize(PAGE_STEP) }}>Reset Filters</Button>
            </FilterAction>
          </FilterBar>
          <Show when={isLoading}>
            <Grid cols={2} gap={3}>
              <Skeleton height="lg" />
              <Skeleton height="lg" />
            </Grid>
          </Show>
          <Show when={!isLoading && !error && items.length === 0}>
            <EmptyState title={status === String(PRAYER_STATUS.pending) ? 'Nothing Waiting For Approval' : 'No Prayer Requests Found'} description={status === String(PRAYER_STATUS.pending) ? 'Every prayer request for the Prayer Wall has been reviewed.' : 'No request matches the filters. Use Reset Filters to see everything.'} icon={<Icon as={HandHeart} />} />
          </Show>
          <Grid cols={2} gap={3}>
            {items.map((row) => (
              <WallCard
                key={row.id}
                id={`cardPrayerRequest${intToText(row.id)}`}
                badge={(
                  <Row gap={2} align="center" wrap>
                    <Badge tone={categoryTone(row.category)}>{row.categoryName}</Badge>
                    <Show when={row.status !== PRAYER_STATUS.active}><Badge tone={statusTone(row.status)}>{row.statusName}</Badge></Show>
                  </Row>
                )}
                text={row.intention !== '' ? row.intention : row.prayFor}
                meta={`${row.audienceName} · ${formatUtcDateTime(row.createdAt)}`}
                count={`${intToText(row.prayedCount)} praying`}
                action={canWrite ? (
                  <Row gap={2} align="center" wrap>
                    <Show when={row.status === PRAYER_STATUS.pending}>
                      <Button id={`btnApprovePrayerRequest${intToText(row.id)}`} size="xs" variant="primary" startIcon={<Icon as={Check} />} disabled={setStatus.isPending} onClick={() => { changeStatus(row, PRAYER_STATUS.active) }}>Approve</Button>
                      <Button id={`btnDeclinePrayerRequest${intToText(row.id)}`} size="xs" variant="outline" startIcon={<Icon as={X} />} disabled={setStatus.isPending} onClick={() => { setToDecline(row) }}>Decline</Button>
                    </Show>
                    <Show when={row.status === PRAYER_STATUS.active && row.audience === 1 && !row.isMine}>
                      <Button id={`btnHidePrayerRequest${intToText(row.id)}`} size="xs" variant="outline" startIcon={<Icon as={EyeOff} />} onClick={() => { setToHide(row) }}>Hide</Button>
                    </Show>
                    {row.isMine ? <Badge tone="neutral">Your request</Badge> : row.status !== PRAYER_STATUS.active ? null : <PillButton id={`btnPrayed${intToText(row.id)}`} kind="action" pressed={row.hasPrayed} disabled={row.audience !== 1 || row.status !== 1 || pray.isPending} icon={<Icon as={row.hasPrayed ? Check : HandHeart} />} onClick={() => { offerPrayer(row.id) }}>{row.hasPrayed ? 'Prayed' : 'I Prayed'}</PillButton>}
                    <Button id={`btnDeletePrayerRequest${intToText(row.id)}`} size="xs" variant="outline" startIcon={<Icon as={Trash2} />} onClick={() => { setToDelete(row) }}>Delete</Button>
                  </Row>
                ) : undefined}
              />
            ))}
          </Grid>
          <Show when={items.length < total && pageSize < PAGE_MAX}>
            <Button id="btnShowMorePrayerRequests" variant="outline" loading={isFetching} onClick={() => { setPageSize((current) => current + PAGE_STEP) }}>Show More</Button>
          </Show>
        </Stack>
      </Card>
      <ConfirmDialog
        id="dlgDeclinePrayerRequest"
        open={toDecline !== null}
        title="Decline Prayer Request"
        message="Are you sure to decline this prayer request? It will not appear on the Prayer Wall, and the member will see that it was declined."
        recordName={toDecline?.prayFor}
        confirmLabel="Decline"
        tone="warning"
        loading={setStatus.isPending}
        onConfirm={() => { if (toDecline) changeStatus(toDecline, PRAYER_STATUS.declined, () => { setToDecline(null) }) }}
        onCancel={() => { setToDecline(null) }}
      />
      <ConfirmDialog
        id="dlgHidePrayerRequest"
        open={toHide !== null}
        title="Hide Prayer Request"
        message="Are you sure to hide this prayer request? It leaves the Prayer Wall."
        recordName={toHide?.prayFor}
        confirmLabel="Hide"
        tone="warning"
        loading={setStatus.isPending}
        onConfirm={() => { if (toHide) changeStatus(toHide, PRAYER_STATUS.hidden, () => { setToHide(null) }) }}
        onCancel={() => { setToHide(null) }}
      />
      <ConfirmDialog
        id="dlgDeletePrayerRequest"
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
    </Stack>
  )
  //#endregion
}
