import { useNavigate, useSearchParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, EmptyState, Skeleton } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { usePublicEvent, usePublicTickets } from '../hooks/usePublicEvents'
import type { CheckoutLine } from '../types/PublicEvent.types'
import { eventIdFromQuery, toCheckoutSignInState, toCheckoutState } from '../utils/publicEventUtils'
import { EventDetailsCard } from './partials/EventDetailsCard'
import { EventPeopleCards } from './partials/EventPeopleCards'
import { EventPhotoGallery } from './partials/EventPhotoGallery'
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
  const token = useSession((s) => s.token)
  //#endregion

  //#region States
  const eventId = eventIdFromQuery(params.get('eventId'))
  const event = usePublicEvent(eventId)
  const tickets = usePublicTickets(eventId)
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
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={<Button id="btnFindEvents" variant="outline" onClick={() => { void navigate('/') }}>Find Events</Button>} />
      <Show when={eventId === undefined}>
        <EmptyState title="Event Not Found" description="Open an event from Find Events." action={<Button id="btnBackToFindEvents" onClick={() => { void navigate('/') }}>Find Events</Button>} />
      </Show>
      <Show when={event.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(event.error)}</Alert>
      </Show>
      <Show when={event.isLoading}>
        <Skeleton height="lg" />
        <Skeleton height="lg" />
      </Show>
      {event.data ? (
        <>
          <EventDetailsCard event={event.data} />
          <EventPeopleCards event={event.data} />
          <EventPhotoGallery event={event.data} />
        </>
      ) : null}
      <Show when={tickets.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(tickets.error)}</Alert>
      </Show>
      <Show when={tickets.isLoading}>
        <Skeleton height="lg" />
      </Show>
      {tickets.data && eventId !== undefined ? <TicketPicker pageTitle={PAGE_TITLE} eventId={eventId} page={tickets.data} onCheckout={checkout} /> : null}
    </Stack>
  )
  //#endregion
}
