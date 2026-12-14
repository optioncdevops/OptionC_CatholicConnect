import { useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Check, HandHeart, ShieldCheck, Trash2 } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { PillButton, PillGroup, WallCard } from '@app/components/prayer'
import { Alert, Badge, Button, ConfirmDialog, EmptyState, Icon, Skeleton, type BadgeTone } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { usePrayForRequest } from '../../../prayer-wall/hooks/usePrayerWall'
import { prayerRequestKeys, useDeletePrayerRequest, usePrayerRequests } from '../../hooks/usePrayerRequests'
import type { PrayerRequestRow } from '../../types/PrayerRequest.types'
import { CATEGORY_OPTIONS, INITIAL_PRAYER_FILTERS, toPrayerRequestQuery, type PrayerRequestFilters } from '../../utils/prayerRequestUtils'

interface PrayerRequestsTabProps {
  pageTitle: string
  canWrite: boolean
}

/** The first page of the list and how much Show More adds; the API maximum is 100, so the list stops at 50 requests. */
const PAGE_STEP = 10
const PAGE_MAX = 50

/** Thanksgiving is green, Healing blue and every other category violet, as on the member wall. */
const categoryTone = (category: number): BadgeTone => (category === 4 ? 'success' : category === 1 ? 'info' : 'primary')

/**
 * Staff Prayer Requests queue, drawn exactly like the member prayer wall: category pills and a grid of intention cards with the category, the audience and date, the prayers offered and a Delete button.
 * The requester's name and contact details stay out of the cards.
 */
export function PrayerRequestsTab({ pageTitle, canWrite }: PrayerRequestsTabProps) {
  //#region Hooks
  const remove = useDeletePrayerRequest()
  const pray = usePrayForRequest()
  const client = useQueryClient()
  //#endregion

  //#region States
  const [pageSize, setPageSize] = useState(PAGE_STEP)
  const [filters, setFilters] = useState<PrayerRequestFilters>(INITIAL_PRAYER_FILTERS)
  const [toDelete, setToDelete] = useState<PrayerRequestRow | null>(null)
  const { data, isLoading, isFetching, error } = usePrayerRequests(toPrayerRequestQuery({ ...INITIAL_TABLE_STATE, pageSize }, filters))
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
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Card
        id="cardPrayerRequests"
        title="Prayer Requests"
        actions={total === 0 ? undefined : <Text size="sm" weight="semibold" tone="muted">{`${intToText(total)} ${total === 1 ? 'request' : 'requests'}`}</Text>}
        icon={<Icon as={ShieldCheck} />}
        header="line"
      >
        <Stack gap={4}>
          <PillGroup>
            <PillButton id="btnPrayerCategoryAll" pressed={category === undefined} onClick={() => { changeFilter('category', '') }}>All</PillButton>
            {CATEGORY_OPTIONS.map((option) => (
              <PillButton key={option.value} id={`btnPrayerCategory${option.value}`} pressed={category === option.value} onClick={() => { changeFilter('category', option.value) }}>{option.label}</PillButton>
            ))}
          </PillGroup>
          <Show when={isLoading}>
            <Grid cols={2} gap={3}>
              <Skeleton height="lg" />
              <Skeleton height="lg" />
            </Grid>
          </Show>
          <Show when={!isLoading && !error && items.length === 0}>
            <EmptyState title="No Prayer Requests Found" description="No request matches the filters." icon={<Icon as={HandHeart} />} />
          </Show>
          <Grid cols={2} gap={3}>
            {items.map((row) => (
              <WallCard
                key={row.id}
                id={`cardPrayerRequest${intToText(row.id)}`}
                badge={<Badge tone={categoryTone(row.category)}>{row.categoryName}</Badge>}
                text={row.intention !== '' ? row.intention : row.prayFor}
                meta={`${row.audienceName} · ${formatUtcDateTime(row.createdAt)}`}
                count={`${intToText(row.prayedCount)} praying`}
                action={canWrite ? (
                  <Row gap={2} align="center">
                    {row.isMine ? <Badge tone="neutral">Your request</Badge> : <PillButton id={`btnPrayed${intToText(row.id)}`} kind="action" pressed={row.hasPrayed} disabled={row.audience !== 1 || row.status !== 1 || pray.isPending} icon={<Icon as={row.hasPrayed ? Check : HandHeart} />} onClick={() => { offerPrayer(row.id) }}>{row.hasPrayed ? 'Prayed' : 'I Prayed'}</PillButton>}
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
