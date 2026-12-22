import { useState } from 'react'
import { ArrowLeft, CalendarDays, Clock, ExternalLink, FileText, Globe, MapPin, Pencil, Repeat, Ticket, UserRound, Video } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, CollapsibleCard, Icon, IconFact, PageSpinner, RecordHero, RecordSection, RichTextView } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDateTime } from '@app/utilities/dateFormat'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { joinFilled } from '@app/utilities/valueConvert'
import { ConvertToNewsModal, type ConvertToNewsTarget } from '../components/ConvertToNewsModal'
import { EventFlyerCard } from '../components/EventFlyerCard'
import { EventGalleryCard } from '../components/EventGalleryCard'
import { EventBannerTile } from '../components/EventImageTile'
import { useEventItem } from '../hooks/useEvents'
import {
  DIOCESE_CALENDAR_PATH, EVENTS_PATH, NEWS_PATH, calendarFromState, canConvertEventToNews, eventDateText, eventIdFromState, eventLocationText, eventOriginFromState, eventRecurrenceText, eventRegistrationText,
  eventStatusName, eventStatusTone, eventTimeText, filesOfKind,
} from '../utils/eventUtils'
import { EVENT_FILE_KIND } from '../validators/Event.validator'

const PAGE_TITLE = 'Events'

/**
 * One event read only (`/view-event`, the id in `location.state`): the banner, the title, the date line (times or "All Day", the recurrence), the schedule note,
 * a side card with Location, Date, Time, Registration and Contact, the map, online and registration links, the short description, the rich text, the flyer (an
 * image shown, a PDF downloaded through the API), the gallery, "More {Category} Events" and the publishing window and audience.
 * The page is opened from the Events list and from Diocese Calendar: the router has no right guard and the API serves `GetEventById`, `GetBanner` and `GetFile`
 * with a read right on Events or on Diocese Calendar, so a calendar-only user reads it too. Back returns to the screen the event was opened from when the state
 * names it (`origin`, with the month, category and sources the calendar showed, handed back so it opens where the person left it); otherwise to Events for a user
 * who can read it, else to Diocese Calendar. Edit only with an Events write right where the API says `isEditable`.
 */
export default function EventViewPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state } = useLocation()
  const id = eventIdFromState(state)
  const access = useFeatureAccess(EVENTS_PATH)
  const newsAccess = useFeatureAccess(NEWS_PATH)
  const event = useEventItem(id)
  //#endregion

  //#region States
  const [toConvert, setToConvert] = useState<ConvertToNewsTarget | null>(null)
  //#endregion

  //#region Functions
  const origin = eventOriginFromState(state)
  const backPath = origin ?? (access.canRead ? EVENTS_PATH : DIOCESE_CALENDAR_PATH)
  const backState = origin === undefined ? undefined : { calendar: calendarFromState(state) }
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={backPath} replace />
  if (event.isLoading) return <PageSpinner />
  if (event.error || !event.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(event.error)}</Alert>
  const { item, parishes, roles, files, related } = event.data
  const images = filesOfKind(files, EVENT_FILE_KIND.image)
  const flyer = filesOfKind(files, EVENT_FILE_KIND.flyer)[0]
  const dateText = eventDateText(item.startDate, item.endDate)
  const timeText = eventTimeText(item.isAllDay, item.timeFrom, item.timeTo)
  const recurrenceText = eventRecurrenceText(item.recurrence, item.recurrenceUntil)

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2}>
            <Show when={access.canWrite && item.isEditable}>
              <Button id="btnEditEvent" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate('/edit-event', { state: { id: item.id } }) }}>Edit</Button>
            </Show>
            <Show when={access.canWrite && newsAccess.canWrite && item.isEditable && canConvertEventToNews(item)}>
              <Button id="btnConvertEventToNews" variant="outline" startIcon={<Icon as={FileText} />} onClick={() => { setToConvert({ id: item.id, title: item.title }) }}>Convert To News</Button>
            </Show>
            <Button id="btnBackToEvents" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(backPath, { state: backState }) }}>Back</Button>
          </Row>
        }
      />
      <Show when={item.hasBanner}>
        <EventBannerTile eventId={item.id} name={item.bannerOriginalName ?? item.title} />
      </Show>
      <RecordHero
        id="cardEventView"
        date={item.startDate}
        badges={
          <>
            <Show when={item.isEditable}><Badge tone={eventStatusTone(item.status)} dot>{eventStatusName(item.status)}</Badge></Show>
            <Badge tone="primary">{item.categoryName}</Badge>
            <Show when={item.isFeatured}><Badge tone="gold">Featured</Badge></Show>
          </>
        }
        title={item.title}
        subtitle={item.shortDescription}
        facts={
          <>
            <IconFact id="txtEventTime" icon={Clock} label="Time" value={timeText} hint={dateText} />
            <IconFact id="txtEventLocation" icon={MapPin} label="Location" value={eventLocationText(item)} />
            <IconFact id="txtEventRegistration" icon={Ticket} label="Registration" value={eventRegistrationText(item)} />
            <IconFact id="txtEventContact" icon={UserRound} label="Contact" value={joinFilled([item.contactName, item.contactEmail, item.contactPhone], ' | ')} />
          </>
        }
      >
        <RecordSection id="sectionEventAbout" title="About The Event">
          <RichTextView id="txtEventDescription" value={item.description} />
        </RecordSection>
        <Show when={item.scheduleNote}>
          <Text id="txtEventScheduleNote" tone="muted" breakWords>{item.scheduleNote}</Text>
        </Show>
        <Show when={recurrenceText}>
          <Row gap={2}><Icon as={Repeat} /><Text id="txtEventRecurrence">{recurrenceText}</Text></Row>
        </Show>
        <Show when={item.mapUrl || item.onlineMeetingUrl || (item.isRegistrationRequired && item.registrationUrl)}>
          <Row gap={2} wrap>
            <Show when={item.mapUrl}>
              <Button id="btnOpenEventMap" variant="outline" startIcon={<Icon as={MapPin} />} onClick={() => { openInNewTab(item.mapUrl ?? '') }}>Open Map</Button>
            </Show>
            <Show when={item.onlineMeetingUrl}>
              <Button id="btnJoinEventOnline" variant="outline" startIcon={<Icon as={Video} />} onClick={() => { openInNewTab(item.onlineMeetingUrl ?? '') }}>Join Online</Button>
            </Show>
            <Show when={item.isRegistrationRequired && item.registrationUrl}>
              <Button id="btnOpenEventRegistration" variant="outline" startIcon={<Icon as={ExternalLink} />} onClick={() => { openInNewTab(item.registrationUrl ?? '') }}>Register</Button>
            </Show>
          </Row>
        </Show>
      </RecordHero>
      <Show when={flyer}>
          <EventFlyerCard eventId={item.id} flyer={flyer} canWrite={false} pageTitle={PAGE_TITLE} />
        </Show>
        <Show when={images.length > 0}>
          <EventGalleryCard eventId={item.id} images={images} canWrite={false} pageTitle={PAGE_TITLE} />
        </Show>
        <Show when={related.length > 0}>
          <CollapsibleCard id="sectionEventRelated" icon={CalendarDays} title={`More ${item.categoryName} Events`}>
            <Stack gap={2}>
              {related.map((other) => (
                <Row key={other.id} gap={3} wrap>
                  <Button
                    id={`btnViewRelatedEvent${String(other.id)}`}
                    variant="ghost"
                    size="sm"
                    startIcon={<Icon as={CalendarDays} />}
                    onClick={() => { void navigate('/view-event', { state: { id: other.id, origin, ...backState } }) }}
                  >
                    {other.title}
                  </Button>
                  <Text as="span" tone="muted">{eventDateText(other.startDate, other.endDate)}</Text>
                </Row>
              ))}
            </Stack>
          </CollapsibleCard>
        </Show>
        <CollapsibleCard id="sectionEventAudienceView" icon={Globe} title="Publishing And Audience">
          <Grid cols={4}>
            <Fact id="txtEventPublishAt" label="Published At" value={formatDateTime(item.publishAt)} />
            <Fact id="txtEventExpiresAt" label="Expires At" value={item.expiresAt ? formatDateTime(item.expiresAt) : 'No Expiration'} />
            <Fact id="txtEventParishes" label="Parishes" value={item.allParishes ? 'All Parishes' : joinFilled(parishes.map((parish) => parish.name))} />
            <Fact id="txtEventRoles" label="Roles" value={roles.length === 0 ? 'Every Role' : joinFilled(roles.map((role) => role.name))} />
          </Grid>
        </CollapsibleCard>
      <ConvertToNewsModal target={toConvert} pageTitle={PAGE_TITLE} onClose={() => { setToConvert(null) }} />
    </Stack>
  )
  //#endregion
}
