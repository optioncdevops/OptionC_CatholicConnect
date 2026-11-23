import { useNavigate, useSearchParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { ApiError } from '@app/config/httpClient'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, EmptyState, Skeleton } from '@app/components/ui'
import { useParticipantSession } from '@modules/participant-session'
import { usePublicEvent, usePublicEventContacts, usePublicTickets } from '../hooks/usePublicEvents'
import type { CheckoutLine } from '../types/PublicEvent.types'
import { eventIdFromQuery, toCheckoutSignInState, toCheckoutState } from '../utils/publicEventUtils'
import { EventContactsCard } from './partials/EventContactsCard'
import { EventDetailsCard } from './partials/EventDetailsCard'
import { EventHeroBand } from './partials/EventHeroBand'
import { EventSectionTabs } from './partials/EventSectionTabs'
import { TicketPicker } from './partials/TicketPicker'

const PAGE_TITLE = 'Event Registration'

/**
 * The landing page of a public event (`/registration?eventId=12`, and `/sharing?eventId=12` for a shared link; the id on the query string is the
 * legacy-compatible public link, the one exception to rule F-22): banner, details, speakers, sponsors, photos and the ticket picker. The server prices
 * every line; Checkout sends the order to `/checkout` when signed in, else to `/sign-in` which returns to the checkout with the same order.
 */
export default function EventLandingPage() {
  //#region Hooks
  const navigate = useNavigate()
  const [params] = useSearchParams()
  const token = useParticipantSession((s) => s.token)
  //#endregion

  //#region States
  const eventId = eventIdFromQuery(params.get('eventId'))
  const event = usePublicEvent(eventId)
  const tickets = usePublicTickets(eventId)
  const contacts = usePublicEventContacts(eventId)
  /** The API answers 404 for an event that does not exist and for one that is not open for registration: one message, not one error per call. */
  const notOpen = event.error instanceof ApiError && event.error.status === 404
  //#endregion

  //#region Handlers
  const checkout = (lines: CheckoutLine[]) => {
    if (eventId === undefined) return
    const state = toCheckoutState(eventId, lines)
    if (token) void navigate('/checkout', { state })
    else void navigate('/sign-in', { state: toCheckoutSignInState(state) })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={eventId === undefined}>
        <EmptyState title="Event Not Found" description="The link is not correct. Ask the organizer for the registration link of the event." />
      </Show>
      <Show when={notOpen}>
        <EmptyState title="Event Not Open For Registration" description="This event is not open for registration, or the link is not correct." />
      </Show>
      <Show when={event.error && !notOpen}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(event.error)}</Alert>
      </Show>
      <Show when={event.isLoading}>
        <Skeleton height="lg" />
        <Skeleton height="lg" />
      </Show>
      {event.data ? (
        <>
          <EventHeroBand event={event.data} />
          <EventDetailsCard event={event.data} />
          <EventSectionTabs event={event.data} />
          <Show when={contacts.data && contacts.data.length > 0}>
            <EventContactsCard contacts={contacts.data ?? []} />
          </Show>
        </>
      ) : null}
      <Show when={tickets.error && !notOpen}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(tickets.error)}</Alert>
      </Show>
      <Show when={tickets.isLoading && !notOpen}>
        <Skeleton height="lg" />
      </Show>
      {tickets.data && eventId !== undefined ? <TicketPicker pageTitle={PAGE_TITLE} eventId={eventId} page={tickets.data} onCheckout={checkout} /> : null}
    </Stack>
  )
  //#endregion
}
