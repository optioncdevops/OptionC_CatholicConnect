import { ArrowLeft, ClipboardList, Images, Mail, Megaphone, Mic, Pencil, Percent, Share2, ShoppingCart, Ticket } from 'lucide-react'
import { useEffect } from 'react'
import { Navigate, useLocation, useNavigate, useParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, PrimaryCard, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDateTime } from '@app/utilities/dateFormat'
import { useLastEvent } from '@modules/event-context'
import { EventImageTile, OrganizerLogoTile } from '../components/EventImageTile'
import { EventStatusCard } from '../components/EventStatusCard'
import { useEvent, useEventOptions } from '../hooks/useEvents'
import { eventIdFromParam, modeLabelOf, targetAmountText, toEventOrigin, toLocalDateTime, toYesNo } from '../utils/eventUtils'

const PAGE_TITLE = 'Event Details'

/**
 * The read-only page of one event (`/events/:id`): every field, the cover images, the organizer logo and the greetings. A role with Write also
 * sees the Edit button (never for a Completed event) and the Status buttons, which are the way to reopen a Completed event; a Read Only role sees
 * no control but Back.
 */
export default function EventViewPage() {
  //#region Hooks
  const params = useParams()
  const location = useLocation()
  const navigate = useNavigate()
  const access = useFeatureAccess('/events')
  const id = eventIdFromParam(params.id)
  const existing = useEvent(id)
  const options = useEventOptions(access.canWrite)
  const speakers = useFeatureAccess('/speakers')
  const sponsors = useFeatureAccess('/sponsors')
  const gallery = useFeatureAccess('/photo-gallery')
  const registration = useFeatureAccess('/registration-form')
  const tickets = useFeatureAccess('/tickets')
  const discounts = useFeatureAccess('/discounts')
  const { rememberEvent } = useLastEvent()
  //#endregion

  //#region Functions
  const origin = toEventOrigin(location.state)
  const eventName = existing.data?.name
  //#endregion

  //#region Effects
  useEffect(() => {
    if (id !== undefined && eventName !== undefined) rememberEvent(id, eventName)
  }, [id, eventName, rememberEvent])
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to="/events" replace />
  if (existing.isLoading) return <PageSpinner />
  if (existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  const event = existing.data
  if (!event) return <PageSpinner />

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <>
            <Button id="btnBackToEvents" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(origin.path) }}>{origin.label}</Button>
            <Show when={access.canWrite && !event.isCompleted}>
              <Button id="btnEditEvent" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate(`/events/${String(event.id)}/edit`) }}>Edit Event</Button>
            </Show>
          </>
        }
      />
      <PrimaryCard title="Basic">
        <Grid cols={3}>
          <Fact id="txtViewEventName" label="Event Name" value={event.name} />
          <Fact id="txtViewMode" label="Mode Of Event" value={modeLabelOf(event.modeOfEvent)} />
          <Fact id="txtViewParticipants" label="Number Of Participants" value={String(event.numberOfParticipants)} />
          <Fact id="txtViewDescription" label="Description" value={event.description} multiline />
          <Fact id="txtViewTags" label="Tags" value={event.tags} />
        </Grid>
      </PrimaryCard>
      <PrimaryCard title="Schedule">
        <Grid cols={3}>
          <Fact id="txtViewStarts" label="Starts" value={formatDateTime(toLocalDateTime(event.startDate, event.startTime))} />
          <Fact id="txtViewEnds" label="Ends" value={formatDateTime(toLocalDateTime(event.endDate, event.endTime))} />
          <Fact id="txtViewTimeZone" label="Time Zone" value={event.timeZoneId} />
        </Grid>
      </PrimaryCard>
      <PrimaryCard title="Where And Who">
        <Grid cols={3}>
          <Fact id="txtViewLocation" label="Location" value={event.locationName} />
          <Fact id="txtViewCategory" label="Category" value={event.categoryName} />
          <Fact id="txtViewEventType" label="Event Type" value={event.eventTypeName} />
          <Fact id="txtViewCoordinator" label="Coordinator" value={event.coordinatorName} />
          <Fact id="txtViewStatus" label="Status" value={event.statusName} />
          <Fact id="txtViewPhase" label="Timing" value={event.phase} />
        </Grid>
      </PrimaryCard>
      <PrimaryCard title="Fund Raising, Volunteers And Sharing">
        <Grid cols={3}>
          <Fact id="txtViewFundRaising" label="Is A Fund Raising Event?" value={toYesNo(event.isFundRaising)} />
          <Fact id="txtViewTargetAmount" label="Target Amount" value={targetAmountText(event)} />
          <Fact id="txtViewVolunteersRequired" label="Are Volunteers Required?" value={toYesNo(event.isVolunteerRequired)} />
          <Fact id="txtViewMaxVolunteers" label="Max Volunteers" value={event.isVolunteerRequired ? String(event.maxVolunteers) : ''} />
          <Fact id="txtViewGlobalShare" label="Shared Globally" value={toYesNo(event.isGlobalShare)} />
        </Grid>
      </PrimaryCard>
      <PrimaryCard title="Greetings">
        <Grid cols={2}>
          <Fact id="txtViewGreeting1" label="Greeting 1" value={event.greeting1} multiline />
          <Fact id="txtViewGreeting2" label="Greeting 2" value={event.greeting2} multiline />
        </Grid>
      </PrimaryCard>
      <PrimaryCard title="Cover Images">
        <Show when={event.images.length === 0}>
          <Text id="txtViewNoImages" tone="muted">No Cover Images Yet.</Text>
        </Show>
        <Show when={event.images.length > 0}>
          <Grid cols={3}>
            {event.images.map((image) => <EventImageTile key={image.id} eventId={event.id} image={image} />)}
          </Grid>
        </Show>
      </PrimaryCard>
      <PrimaryCard title="Organizer Logo">
        <OrganizerLogoTile eventId={event.id} fileName={event.organizerLogoFileName} />
      </PrimaryCard>
      <Show when={speakers.canRead || sponsors.canRead || gallery.canRead}>
        <PrimaryCard title="Content">
          <Row wrap>
            <Show when={speakers.canRead}>
              <Button id="btnEventSpeakers" variant="outline" startIcon={<Icon as={Mic} />} onClick={() => { void navigate(`/speakers?eventId=${String(event.id)}`) }}>Speakers</Button>
            </Show>
            <Show when={sponsors.canRead}>
              <Button id="btnEventSponsors" variant="outline" startIcon={<Icon as={Megaphone} />} onClick={() => { void navigate(`/sponsors?eventId=${String(event.id)}`) }}>Sponsors</Button>
            </Show>
            <Show when={gallery.canRead}>
              <Button id="btnEventPhotoGallery" variant="outline" startIcon={<Icon as={Images} />} onClick={() => { void navigate(`/photo-gallery?eventId=${String(event.id)}`) }}>Photo Gallery</Button>
            </Show>
          </Row>
        </PrimaryCard>
      </Show>
      <Show when={registration.canRead || tickets.canRead || discounts.canRead || access.canRead}>
        <PrimaryCard title="Registration And Promotions">
          <Row wrap>
            <Show when={registration.canRead}>
              <Button id="btnEventRegistrationForm" variant="outline" startIcon={<Icon as={ClipboardList} />} onClick={() => { void navigate(`/registration-form?eventId=${String(event.id)}`) }}>Registration Form</Button>
            </Show>
            <Show when={tickets.canRead}>
              <Button id="btnEventTickets" variant="outline" startIcon={<Icon as={Ticket} />} onClick={() => { void navigate(`/tickets?eventId=${String(event.id)}`) }}>Tickets</Button>
            </Show>
            <Show when={registration.canRead}>
              <Button id="btnEventOrders" variant="outline" startIcon={<Icon as={ShoppingCart} />} onClick={() => { void navigate(`/orders?eventId=${String(event.id)}`) }}>Orders</Button>
            </Show>
            <Show when={discounts.canRead}>
              <Button id="btnEventDiscounts" variant="outline" startIcon={<Icon as={Percent} />} onClick={() => { void navigate(`/discounts?eventId=${String(event.id)}`) }}>Discounts</Button>
            </Show>
            <Show when={access.canRead}>
              <Button id="btnEventMarketing" variant="outline" startIcon={<Icon as={Share2} />} onClick={() => { void navigate(`/marketing?eventId=${String(event.id)}`) }}>Marketing</Button>
              <Button id="btnEventSendInvitations" variant="outline" startIcon={<Icon as={Mail} />} onClick={() => { void navigate(`/send-invitations?eventId=${String(event.id)}`) }}>Send Invitations</Button>
            </Show>
          </Row>
        </PrimaryCard>
      </Show>
      {access.canWrite && options.data && <EventStatusCard eventId={event.id} currentStatusId={event.statusId} statuses={options.data.statuses} pageTitle={PAGE_TITLE} />}
    </Stack>
  )
  //#endregion
}
