import { ArrowLeft, CalendarDays, HandHeart, Images, Info, MapPin, MessageSquare, Pencil, Image as ImageIcon } from '@app/components/icons/fontAwesome'
import { useEffect } from 'react'
import { Navigate, useLocation, useNavigate, useParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { Section, SectionPanel, SectionRow } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDateTime } from '@app/utilities/dateFormat'
import { useLastEvent } from '@modules/event-context'
import { EventImageTile, OrganizerLogoTile } from '../components/EventImageTile'
import { useEvent } from '../hooks/useEvents'
import { EVENT_MODES, eventIdFromParam, modeLabelOf, stripGreetingLabel, targetAmountText, toEventOrigin, toLocalDateTime, toYesNo } from '../utils/eventUtils'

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
            <Button id="btnBackToEvents" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(origin.path) }}>{origin.label}</Button>
            <Show when={access.canWrite && !event.isCompleted && !event.isArchived}>
              <Button id="btnEditEvent" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate(`/events/${String(event.id)}/edit`) }}>Edit Event</Button>
            </Show>
          </>
        }
      />
      <SectionPanel>
        <Section id="secEventBasic" title="Basic" icon={<Icon as={Info} size="lg" />}>
          <Grid cols={3}>
            <Fact strongLabel id="txtViewEventName" label="Event Name" value={event.name} />
            <Fact strongLabel id="txtViewMode" label="Mode Of Event" value={modeLabelOf(event.modeOfEvent)} />
            <Fact strongLabel id="txtViewParticipants" label="Capacity" value={String(event.numberOfParticipants)} />
            <Fact strongLabel id="txtViewDescription" label="Description" value={event.description} multiline />
          </Grid>
        </Section>
        <SectionRow>
          <Section id="secEventSchedule" title="Schedule" icon={<Icon as={CalendarDays} size="lg" />}>
            <Grid cols={2}>
              <Fact strongLabel id="txtViewStarts" label="Starts" value={formatDateTime(toLocalDateTime(event.startDate, event.startTime))} />
              <Fact strongLabel id="txtViewEnds" label="Ends" value={formatDateTime(toLocalDateTime(event.endDate, event.endTime))} />
            </Grid>
          </Section>
          <Section id="secEventWhereWho" title="Where And Who" icon={<Icon as={MapPin} size="lg" />}>
            <Grid cols={2}>
              <Show when={String(event.modeOfEvent) === EVENT_MODES.online} fallback={<Fact strongLabel id="txtViewLocation" label="Location" value={event.locationName} />}>
                <Fact strongLabel id="txtViewMeetingLink" label="Meeting Link" value={event.meetingLink ?? ''} />
              </Show>
              <Fact strongLabel id="txtViewCategory" label="Category" value={event.categoryName} />
              <Fact strongLabel id="txtViewEventType" label="Event Type" value={event.eventTypeName} />
              <Fact strongLabel id="txtViewCoordinator" label="Coordinator" value={event.coordinatorName} />
            </Grid>
          </Section>
        </SectionRow>
        <SectionRow>
          <Section id="secEventFundRaising" title="Fundraising And Sharing" icon={<Icon as={HandHeart} size="lg" />}>
            <Grid cols={2}>
              <Fact strongLabel id="txtViewCurrency" label="Currency" value={event.currencyCode ?? ''} />
              <Fact strongLabel id="txtViewFundRaising" label="Is a fundraising event?" value={toYesNo(event.isFundRaising)} />
              <Show when={event.isFundRaising}>
                <Fact strongLabel id="txtViewTargetAmount" label="Target Amount" value={targetAmountText(event)} />
              </Show>
              <Fact strongLabel id="txtViewGlobalShare" label="Share Globally" value={toYesNo(event.isGlobalShare)} />
            </Grid>
          </Section>
          <Section id="secEventGreetings" title="Greetings" icon={<Icon as={MessageSquare} size="lg" />}>
            <Grid cols={1}>
              <Fact strongLabel id="txtViewGreeting1" label="Welcome Headline" value={stripGreetingLabel(event.greeting1)} multiline />
              <Fact strongLabel id="txtViewGreeting2" label="Welcome Message" value={stripGreetingLabel(event.greeting2)} multiline />
            </Grid>
          </Section>
        </SectionRow>
        <SectionRow>
          <Section id="secEventCoverImages" title="Cover Images" icon={<Icon as={Images} size="lg" />}>
            <Show when={event.images.length === 0}>
              <Text id="txtViewNoImages" tone="muted">No cover images yet.</Text>
            </Show>
            <Show when={event.images.length > 0}>
              <Grid cols={2}>
                {event.images.map((image) => <EventImageTile key={image.id} eventId={event.id} image={image} />)}
              </Grid>
            </Show>
          </Section>
          <Section id="secEventOrganizerLogo" title="Event Logo" icon={<Icon as={ImageIcon} size="lg" />}>
            <OrganizerLogoTile eventId={event.id} fileName={event.organizerLogoFileName} />
          </Section>
        </SectionRow>
      </SectionPanel>
    </Stack>
  )
  //#endregion
}
