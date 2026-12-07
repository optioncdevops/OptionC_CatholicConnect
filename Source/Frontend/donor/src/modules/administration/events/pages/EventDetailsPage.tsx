import { useState } from 'react'
import { ArrowLeft, CalendarDays, CreditCard, Heart, Images } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FormActions } from '@app/components/form'
import { Fact, Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, ProgressBar } from '@app/components/ui'
import { Section, SectionPanel } from '@app/components/workspace'
import { formatDate, toInputTime } from '@app/utilities/dateFormat'
import { formatMoney } from '@app/utilities/money'
import { useSession } from '@app/stores/sessionStore'
import { DonorEventImageTile } from '../components/DonorEventImageTile'
import { useAddToWishlist, useDonorEventDetails, useRemoveFromWishlist } from '../hooks/useDonorEvents'
import { DONOR_EVENT_PATHS, EVENT_ROLES, currentWishlistId, detailsStateOf, percentLabel, raisedPercent } from '../utils/donorEventUtils'
import { EVENT_PATHS, eventStatusLabel } from '../utils/eventUtils'

const PAGE_TITLE = 'Event Details'

/**
 * Event Details (`/event-details`, `location.state` `{ eventId, fromWishlist? }`; legacy `event-info`): Posted By, the dates and times, the
 * location, the status, Goal and (when the event shows it) Raised with its percentage, No of Donors Donated, the real Invited By / Group / Date,
 * the description and the images. A donor gets Donate (when the organisation can take the payment) and Add To Wishlist (not when opened from
 * My Wishlist); the Admin reads it only. Back, in the title band (owner request 2026-12-07), goes back to the page it was opened from.
 */
export default function EventDetailsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state: routeState } = useLocation()
  const route = detailsStateOf(routeState)
  const user = useSession((state) => state.user)
  const details = useDonorEventDetails(route?.eventId)
  const interested = useAddToWishlist()
  const uninterested = useRemoveFromWishlist()
  //#endregion

  //#region States
  const event = details.data
  const isDonor = user?.roleId !== EVENT_ROLES.admin
  const percent = event ? raisedPercent(event) : 0
  // The heart toggles: empty adds the event to My Wishlist, filled removes it (owner, 2026-11-25). `answered` keeps the row each answer gave (0 = removed).
  const [answered, setAnswered] = useState<ReadonlyMap<number, number>>(() => new Map())
  const wishlistId = event ? currentWishlistId(event, answered) : 0
  const inWishlist = wishlistId !== 0
  const canDonate = isDonor && event?.canPay === true
  const canWishlist = isDonor && event !== undefined && route?.fromWishlist !== true
  //#endregion

  //#region Handlers
  const handleDonate = () => { if (event) void navigate(DONOR_EVENT_PATHS.donation, { state: { eventId: event.eventId } }) }

  const handleWishlist = () => {
    if (!event) return
    const remember = (rowId: number) => { setAnswered((current) => new Map(current).set(event.eventId, rowId)) }
    if (wishlistId > 0) {
      uninterested.mutate(wishlistId, {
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

  const handleBack = () => { void navigate(-1) }
  //#endregion

  //#region Render
  if (!route) return <Navigate to={EVENT_PATHS.list} replace />
  if (details.isLoading) return <PageSpinner />

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnBackEventDetails" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={handleBack}>Back</Button>}
      />
      <Show when={details.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(details.error)}</Alert>
      </Show>
      {event && (
        <>
          <SectionPanel>
            <Section id="secEventInfo" title={event.eventName} description="What the event is and how it is going" icon={<Icon as={CalendarDays} size="lg" />}>
              <Stack gap={4}>
                <Grid cols={3}>
                  <Fact id="txtPostedBy" label="Posted By" value={event.organizationName} />
                  <Fact id="txtStartDate" label="Start Date" value={`${formatDate(event.startDate)} ${toInputTime(event.startTime)}`.trim()} />
                  <Fact id="txtEndDate" label="End Date" value={`${formatDate(event.endDate)} ${toInputTime(event.endTime)}`.trim()} />
                  <Fact id="txtLocation" label="Location" value={event.location} />
                  <Fact id="txtCurrentStatus" label="Current Status" value={eventStatusLabel(event.statusId)} />
                  <Fact id="txtDonorCount" label="No Of Donors Donated" value={String(event.donorCount)} />
                  <Fact id="txtGoal" label="Goal" value={formatMoney(event.goalAmount)} />
                  <Show when={event.isRaisedShown}>
                    <Fact id="txtRaised" label="Raised" value={`${formatMoney(event.raisedAmount)} (${percentLabel(percent)})`} />
                  </Show>
                </Grid>
                <Show when={event.isRaisedShown}>
                  <ProgressBar value={percent} label="Raised" tone="success" showValue />
                </Show>
                <Show when={event.invitedByName || event.invitedGroupName}>
                  <Grid cols={3}>
                    <Fact id="txtInvitedBy" label="Invited By" value={event.invitedByName} />
                    <Fact id="txtInvitedGroup" label="Invited Group Name" value={event.invitedGroupName} />
                    <Fact id="txtInvitedOn" label="Invited Date" value={formatDate(event.invitedOn)} />
                  </Grid>
                </Show>
                <Fact id="txtDescription" label="Description" value={event.description} multiline />
              </Stack>
            </Section>
            <Show when={event.images.length > 0}>
              <Section id="secEventImages" title="Images" description="The pictures of the event" icon={<Icon as={Images} size="lg" />}>
                <Grid cols={3}>
                  {event.images.map((image, index) => (
                    <DonorEventImageTile key={image.eventImageId} eventId={event.eventId} imageId={image.eventImageId} caption={`Image ${String(index + 1)}`} />
                  ))}
                </Grid>
              </Section>
            </Show>
          </SectionPanel>
        </>
      )}
      {/* The donor's own actions stay under the details; the row is left out when there is none (the Admin). */}
      <Show when={canDonate || canWishlist}>
        <FormActions variant="inline">
          <Show when={canDonate}>
            <Button id="btnDonateEvent" variant="primary" startIcon={<Icon as={CreditCard} />} onClick={handleDonate}>Donate</Button>
          </Show>
          <Show when={canWishlist}>
            <Button id="btnAddToWishlist" variant="secondary" startIcon={<Icon as={Heart} filled={inWishlist} />} loading={interested.isPending || uninterested.isPending} onClick={handleWishlist}>{wishlistId > 0 ? 'Remove From Wishlist' : 'Add To Wishlist'}</Button>
          </Show>
        </FormActions>
      </Show>
    </Stack>
  )
  //#endregion
}
