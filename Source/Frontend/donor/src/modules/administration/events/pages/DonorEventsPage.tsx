import { useState } from 'react'
import { CalendarDays, Search } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTablePagination } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { InputField, Select } from '@app/components/formControls'
import { FilterBar, Grid, PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, EmptyState, Icon, SecondaryCard, Skeleton } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { idToText } from '@app/utilities/valueConvert'
import { useAddToWishlist, useDonorEventCards, useRemoveFromWishlist } from '../hooks/useDonorEvents'
import type { DonorEventCard, DonorEventQuery } from '../types/DonorEvent.types'
import { DONOR_EVENT_PATHS, DONOR_STATUS_OPTIONS, currentWishlistId, groupByOrganization, statusFilterOf } from '../utils/donorEventUtils'
import { DonorEventCardTile } from './partials/DonorEventCardTile'
import { ShareEventModal } from './partials/ShareEventModal'

const PAGE_TITLE = 'Events'

/**
 * Events (`/events` for a Donor, menu 306; legacy `event`): the fund-raising events of the organisations the donor belongs to, grouped under
 * their organisation, paged and searched on the server (event or organisation name), Planning and Active by default with a status filter
 * (Planning, Active, Completed). Each card offers View, Donate (when the organisation can take the payment), Interested (My Wishlist) and Share.
 */
export default function DonorEventsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const interested = useAddToWishlist()
  const uninterested = useRemoveFromWishlist()
  //#endregion

  //#region States
  const [pageIndex, setPageIndex] = useState(0)
  const [pageSize, setPageSize] = useState<number>(appConfig.defaultPageSize)
  const [search, setSearch] = useState('')
  const [status, setStatus] = useState('')
  const [toShare, setToShare] = useState<DonorEventCard | null>(null)
  const debouncedSearch = useDebounce(search, appConfig.searchDebounceMs)
  const query: DonorEventQuery = { pageNumber: pageIndex + 1, pageSize, search: debouncedSearch.trim() || undefined, statusId: statusFilterOf(status) }
  const { data, isLoading, isFetching, error } = useDonorEventCards(query)
  const groups = groupByOrganization(data?.items ?? [])
  //#endregion

  // The heart toggles: empty adds the event to My Wishlist, filled removes it (owner, 2026-11-25). `answered` keeps the row each answer gave (0 = removed).
  const [answered, setAnswered] = useState<ReadonlyMap<number, number>>(() => new Map())

  //#region Handlers
  const handleSearch = (value: string) => {
    setSearch(value)
    setPageIndex(0)
  }

  const handleStatus = (value: string) => {
    setStatus(value)
    setPageIndex(0)
  }

  const handlePageSize = (value: number) => {
    setPageSize(value)
    setPageIndex(0)
  }

  const handleView = (event: DonorEventCard) => { void navigate(DONOR_EVENT_PATHS.details, { state: { eventId: event.eventId } }) }

  const handleDonate = (event: DonorEventCard) => { void navigate(DONOR_EVENT_PATHS.donation, { state: { eventId: event.eventId } }) }

  const handleInterested = (event: DonorEventCard) => {
    const remember = (rowId: number) => { setAnswered((current) => new Map(current).set(event.eventId, rowId)) }
    const rowId = currentWishlistId(event, answered)
    if (rowId > 0) {
      uninterested.mutate(rowId, {
        onSuccess: (result) => { remember(0); notify.result(PAGE_TITLE, result) },
        onError: (e) => { notify.failure(PAGE_TITLE, e) },
      })
      return
    }
    interested.mutate(event.eventId, {
      onSuccess: (result) => { remember(result.data.wishlistId > 0 ? result.data.wishlistId : -1); notify.result(PAGE_TITLE, result) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
      <FilterBar>
        <Select id="filterEventStatus" label="Status" placeholder="Planning And Active" options={DONOR_STATUS_OPTIONS} searchable={false} value={status} onChange={(value) => { handleStatus(value ?? '') }} />
        <InputField id="txtSearchEvents" name="txtSearchEvents" label="Search" placeholder="Search..." startIcon={<Icon as={Search} />} value={search} onChange={(e) => { handleSearch(e.target.value) }} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={isLoading}>
        <Grid cols={3}>
          <Skeleton height="lg" />
          <Skeleton height="lg" />
          <Skeleton height="lg" />
        </Grid>
      </Show>
      <Show when={!isLoading && !error && groups.length === 0}>
        <EmptyState icon={<Icon as={CalendarDays} size="lg" />} title="No Events Found" description="No organization you belong to has an event to show, or try a different search or status." />
      </Show>
      {groups.map((group) => (
        <SecondaryCard key={group.organizationId} id={`cardOrganization${idToText(group.organizationId)}`} title={group.organizationName || '-'}>
          <Grid cols={3}>
            {group.events.map((event) => (
              <DonorEventCardTile
                key={event.eventId}
                event={event}
                interestedLoading={(interested.isPending && interested.variables === event.eventId) || (uninterested.isPending && uninterested.variables === currentWishlistId(event, answered))}
                inWishlist={currentWishlistId(event, answered) !== 0}
                onView={handleView}
                onDonate={handleDonate}
                onInterested={handleInterested}
                onShare={setToShare}
              />
            ))}
          </Grid>
        </SecondaryCard>
      ))}
      <Show when={(data?.totalCount ?? 0) > 0}>
        <DataTablePagination id="tblDonorEvents" pageIndex={pageIndex} pageSize={pageSize} total={data?.totalCount ?? 0} onPageChange={setPageIndex} onPageSizeChange={handlePageSize} />
      </Show>
      <Show when={isFetching && !isLoading}>
        <Skeleton height="sm" />
      </Show>
      </PagePanel>
      <ShareEventModal event={toShare} pageTitle={PAGE_TITLE} onClose={() => { setToShare(null) }} />
    </Stack>
  )
  //#endregion
}
