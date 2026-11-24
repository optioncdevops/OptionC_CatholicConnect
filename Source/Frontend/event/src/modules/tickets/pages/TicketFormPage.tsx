import { Navigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE } from '@app/components/dataTable'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { TicketLockNotice } from '../components/TicketLockNotice'
import { useTicket, useTicketList, useTicketTypes } from '../hooks/useTickets'
import { ticketListPath, toTicketFormState, toTicketQuery, usedPlaces } from '../utils/ticketUtils'
import { TicketForm } from './partials/TicketForm'
import { EventBand, useRouteIdentity } from '@modules/event-context'

const PAGE_TITLE = 'Ticket Details'

/** The first page of the list, up to the 50 tickets an event can have: the event header (name, Completed, module switch, end and time zone) and the places the tickets use. */
const HEADER_STATE = { ...INITIAL_TABLE_STATE, pageSize: 50 }

/**
 * Add (`/add-ticket`) and edit (`/edit-ticket`) a ticket of one event; the event and the ticket id travel in the router state (rule F-22), a page
 * opened without them returns to the list. The form is read only (no Save) for a Read Only role, a Completed event or an event whose Registration
 * Form module is off: the list opens it as View then.
 */
export default function TicketFormPage() {
  //#region Hooks
  const access = useFeatureAccess('/tickets')
  const formState = toTicketFormState(useRouteIdentity())
  const eventId = formState?.eventId ?? 0
  const header = useTicketList(toTicketQuery(eventId, HEADER_STATE))
  const existing = useTicket(eventId, formState?.id)
  const types = useTicketTypes()
  //#endregion

  //#region Render
  if (!formState) return <Navigate to="/tickets" replace />
  if (header.isLoading || existing.isLoading || types.isLoading) return <PageSpinner />
  if (header.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(header.error)}</Alert>
  if (existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (types.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(types.error)}</Alert>
  if (!header.data || !types.data || (formState.id !== undefined && !existing.data)) return <PageSpinner />

  const event = header.data
  const placesLeft = Math.max(0, event.numberOfParticipants - usedPlaces(event.items, formState.id))
  const canChange = access.canWrite && !event.isCompleted && event.isModuleEnabled
  if (formState.id === undefined && !canChange) return <Navigate to={ticketListPath(eventId)} replace />
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <EventBand id="txtTicketEventName" eventId={eventId} name={event.eventName} />
      <TicketLockNotice pageTitle={PAGE_TITLE} isCompleted={event.isCompleted} isModuleEnabled={event.isModuleEnabled} />
      <TicketForm key={existing.data?.id ?? 0} eventId={eventId} event={event} placesLeft={placesLeft} ticket={existing.data} types={types.data} canChange={canChange} pageTitle={PAGE_TITLE} />
    </Stack>
  )
  //#endregion
}
