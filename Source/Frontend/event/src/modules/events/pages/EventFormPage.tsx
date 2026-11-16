import { Navigate, useNavigate, useParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, PageSpinner, Tabs } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useSession } from '@app/stores/sessionStore'
import { EventStatusCard } from '../components/EventStatusCard'
import { useEvent, useEventModuleSwitches, useEventOptions } from '../hooks/useEvents'
import { BASIC_INFO_TAB, eventIdFromParam, eventModuleLink, toEventPageTabs } from '../utils/eventUtils'
import { EventForm } from './partials/EventForm'
import { EventGreetingsCard } from './partials/EventGreetingsCard'
import { EventImagesCard } from './partials/EventImagesCard'
import { OrganizerLogoCard } from './partials/OrganizerLogoCard'

const PAGE_TITLE = 'Event Details'

/**
 * Add (`/events/new`) and edit (`/events/:id/edit`) an event of the signed-in user's parish. The edit page also carries the Status buttons and
 * the Cover Images, Organizer Logo and Greetings cards, each saving by its own endpoint. A Completed event is read only here (the API locks it
 * too) except for the Status buttons, which reopen it. A role with Read Only only sees the view page: it never reaches a form.
 * The edit page has tabs, as the per-event menu of the legacy EMS: Event Basic Info (this form), then the pages of the modules the event's
 * settings allow (`toEventPageTabs`); such a tab opens its page on this event.
 */
export default function EventFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const params = useParams()
  const access = useFeatureAccess('/events')
  const menu = useSession((state) => state.menu)
  const id = eventIdFromParam(params.id)
  const isEdit = params.id !== undefined
  const existing = useEvent(id)
  const options = useEventOptions()
  const switches = useEventModuleSwitches(isEdit ? id : undefined)
  //#endregion

  //#region Handlers
  const handleTab = (key: string) => {
    if (key !== BASIC_INFO_TAB && id !== undefined) void navigate(eventModuleLink(key, id))
  }
  //#endregion

  //#region Render
  if (!access.canWrite) return <Navigate to={id === undefined ? '/events' : `/events/${String(id)}`} replace />
  if (isEdit && id === undefined) return <Navigate to="/events" replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  if (!options.data || (isEdit && !existing.data)) return <PageSpinner />

  const event = existing.data
  const locked = event?.isCompleted ?? false
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      {event && <Tabs id="tabsEvent" items={toEventPageTabs(event, switches.data, menu)} value={BASIC_INFO_TAB} onChange={handleTab} />}
      {switches.error && <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(switches.error)}</Alert>}
      <EventForm key={event?.id ?? 0} event={event} currentStatusId={event?.statusId} options={options.data} locked={locked} pageTitle={PAGE_TITLE} />
      {event && (
        <Stack gap={6}>
          <EventStatusCard eventId={event.id} currentStatusId={event.statusId} statuses={options.data.statuses} pageTitle={PAGE_TITLE} />
          <EventImagesCard eventId={event.id} images={event.images} locked={locked} pageTitle={PAGE_TITLE} />
          <OrganizerLogoCard eventId={event.id} fileName={event.organizerLogoFileName} locked={locked} pageTitle={PAGE_TITLE} />
          <EventGreetingsCard event={event} locked={locked} pageTitle={PAGE_TITLE} />
        </Stack>
      )}
    </Stack>
  )
  //#endregion
}
