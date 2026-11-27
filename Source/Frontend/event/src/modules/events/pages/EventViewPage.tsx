import { ArrowLeft, CalendarDays, ClipboardList, HandHeart, Images, Info, Mail, Megaphone, MapPin, MessageSquare, Mic, Pencil, Percent, Share2, ShoppingCart, Ticket, Image as ImageIcon } from '@app/components/icons/fontAwesome'
import { useEffect } from 'react'
import { Navigate, useLocation, useNavigate, useParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { Section, SectionPanel, SectionRow } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDateTime } from '@app/utilities/dateFormat'
import { useLastEvent } from '@modules/event-context'
import { EventImageTile, OrganizerLogoTile } from '../components/EventImageTile'
import { EventStatusAction } from '../components/EventStatusAction'
import { useEvent, useEventOptions } from '../hooks/useEvents'
import { eventHasEnded, eventIdFromParam, modeLabelOf, targetAmountText, toEventOrigin, toLocalDateTime, toYesNo } from '../utils/eventUtils'

const PAGE_TITLE = 'Event Details'

/**
 * The read-only page of one event (`/events/:id`): every field, the cover images, the organizer logo and the greetings. A role with Write also
 * sees the Edit button (never for a Completed event) and the Status icon button, whose menu is the only place to change the status and the way to reopen a
 * Completed event; a Read Only role sees no control but Back.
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
    <Stack gap={4}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <>
            {access.canWrite && options.data && <EventStatusAction eventId={event.id} currentStatusId={event.statusId} currentStatusName={event.statusName ?? ''} ended={eventHasEnded(event)} statuses={options.data.statuses} pageTitle={PAGE_TITLE} />}
            <Button id="btnBackToEvents" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(origin.path) }}>{origin.label}</Button>
            <Show when={access.canWrite && !event.isCompleted}>
              <Button id="btnEditEvent" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate(`/events/${String(event.id)}/edit`) }}>Edit Event</Button>
            </Show>
          </>
        }
      />
      <SectionPanel>
        <Section id="secEventBasic" title="Basic" description="The name, the mode and the capacity of the event" icon={<Icon as={Info} size="lg" />}>
          <Grid cols={3}>
            <Fact id="txtViewEventName" label="Event Name" value={event.name} />
            <Fact id="txtViewMode" label="Mode Of Event" value={modeLabelOf(event.modeOfEvent)} />
            <Fact id="txtViewParticipants" label="Capacity" value={String(event.numberOfParticipants)} />
            <Fact id="txtViewDescription" label="Description" value={event.description} multiline />
          </Grid>
        </Section>
        <SectionRow>
          <Section id="secEventSchedule" title="Schedule" description="When the event starts and ends" icon={<Icon as={CalendarDays} size="lg" />}>
            <Grid cols={2}>
              <Fact id="txtViewStarts" label="Starts" value={formatDateTime(toLocalDateTime(event.startDate, event.startTime))} />
              <Fact id="txtViewEnds" label="Ends" value={formatDateTime(toLocalDateTime(event.endDate, event.endTime))} />
              <Fact id="txtViewTimeZone" label="Time Zone" value={event.timeZoneId} />
            </Grid>
          </Section>
          <Section id="secEventWhereWho" title="Where And Who" description="The place, the type and the people in charge" icon={<Icon as={MapPin} size="lg" />}>
            <Grid cols={2}>
              <Fact id="txtViewLocation" label="Location" value={event.locationName} />
              <Fact id="txtViewCategory" label="Category" value={event.categoryName} />
              <Fact id="txtViewEventType" label="Event Type" value={event.eventTypeName} />
              <Fact id="txtViewCoordinator" label="Coordinator" value={event.coordinatorName} />
              <Fact id="txtViewStatus" label="Status" value={event.statusName} />
            </Grid>
          </Section>
        </SectionRow>
        <SectionRow>
          <Section id="secEventFundRaising" title="Fund Raising And Sharing" description="The currency, the target and who can see the event" icon={<Icon as={HandHeart} size="lg" />}>
            <Grid cols={2}>
              <Fact id="txtViewCurrency" label="Currency" value={event.currencyCode ?? ''} />
              <Fact id="txtViewFundRaising" label="Is A Fund Raising Event?" value={toYesNo(event.isFundRaising)} />
              <Show when={event.isFundRaising}>
                <Fact id="txtViewTargetAmount" label="Target Amount" value={targetAmountText(event)} />
              </Show>
              <Fact id="txtViewGlobalShare" label="Share Globally" value={toYesNo(event.isGlobalShare)} />
            </Grid>
          </Section>
          <Section id="secEventGreetings" title="Greetings" description="The welcome texts shown to participants" icon={<Icon as={MessageSquare} size="lg" />}>
            <Grid cols={1}>
              <Fact id="txtViewGreeting1" label="Welcome Headline" value={event.greeting1} multiline />
              <Fact id="txtViewGreeting2" label="Welcome Message" value={event.greeting2} multiline />
            </Grid>
          </Section>
        </SectionRow>
        <SectionRow>
          <Section id="secEventCoverImages" title="Cover Images" description="The pictures of the event page" icon={<Icon as={Images} size="lg" />}>
            <Show when={event.images.length === 0}>
              <Text id="txtViewNoImages" tone="muted">No Cover Images Yet.</Text>
            </Show>
            <Show when={event.images.length > 0}>
              <Grid cols={2}>
                {event.images.map((image) => <EventImageTile key={image.id} eventId={event.id} image={image} />)}
              </Grid>
            </Show>
          </Section>
          <Section id="secEventOrganizerLogo" title="Organizer Logo" description="The logo of the organiser" icon={<Icon as={ImageIcon} size="lg" />}>
            <OrganizerLogoTile eventId={event.id} fileName={event.organizerLogoFileName} />
          </Section>
        </SectionRow>
        <Show when={speakers.canRead || sponsors.canRead || gallery.canRead || registration.canRead || tickets.canRead || discounts.canRead || access.canRead}>
          <SectionRow>
            <Show when={speakers.canRead || sponsors.canRead || gallery.canRead}>
              <Section id="secEventContent" title="Content" description="Speakers, sponsors and photos of the event" icon={<Icon as={Mic} size="lg" />}>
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
              </Section>
            </Show>
            <Show when={registration.canRead || tickets.canRead || discounts.canRead || access.canRead}>
              <Section id="secEventRegistration" title="Registration And Promotions" description="Tickets, orders and the ways to invite people" icon={<Icon as={ClipboardList} size="lg" />}>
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
                    <Button id="btnEventMarketing" variant="outline" startIcon={<Icon as={Share2} />} onClick={() => { void navigate(`/marketing?eventId=${String(event.id)}`) }}>Promotion Links</Button>
                    <Button id="btnEventSendInvitations" variant="outline" startIcon={<Icon as={Mail} />} onClick={() => { void navigate(`/send-invitations?eventId=${String(event.id)}`) }}>Send Invitations</Button>
                  </Show>
                </Row>
              </Section>
            </Show>
          </SectionRow>
        </Show>
      </SectionPanel>
    </Stack>
  )
  //#endregion
}
