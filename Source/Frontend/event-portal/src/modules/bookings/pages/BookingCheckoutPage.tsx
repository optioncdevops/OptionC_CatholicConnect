import { useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Heading, PageHeader, Stack } from '@app/components/layout'
import { Alert, Button, EmptyState, PageSpinner } from '@app/components/ui'
import { useBookingProfile, useBookingTickets, usePricePreviews, useRegistrationForm } from '../hooks/useBookings'
import { lineTicketName } from '../utils/bookingUtils'
import { parseCheckoutState } from '../validators/Booking.validator'
import { CheckoutForm } from './partials/CheckoutForm'

const PAGE_TITLE = 'Checkout'

/** No lines, no event: the same stable value for every render of a page opened without the state. */
const NO_LINES: never[] = []

/**
 * Checkout (`/checkout`): the event and the ticket lines chosen on the landing page travel in the router state (rule F-22); a page opened without
 * them offers the way back to the events. One attendee block per ticket bought, the server price of every line and the total; Complete Registration
 * books the tickets.
 */
export default function BookingCheckoutPage() {
  //#region Hooks
  const location = useLocation()
  const navigate = useNavigate()
  const checkout = parseCheckoutState(location.state)
  const eventId = checkout?.eventId ?? 0
  const lines = checkout?.lines ?? NO_LINES
  const tickets = useBookingTickets(eventId)
  const form = useRegistrationForm(eventId)
  const profile = useBookingProfile()
  const previews = usePricePreviews(eventId, lines)
  //#endregion

  //#region Render
  if (!checkout) {
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
        <EmptyState
          title="No Tickets Selected"
          description="Choose an event and its tickets first."
          action={<Button id="btnFindEvents" onClick={() => { void navigate('/') }}>Find Events</Button>}
        />
      </Stack>
    )
  }
  if (tickets.isLoading || form.isLoading || profile.isLoading || previews.isLoading) return <PageSpinner />
  if (tickets.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(tickets.error)}</Alert>
  if (form.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(form.error)}</Alert>
  if (profile.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(profile.error)}</Alert>
  if (previews.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(previews.error)}</Alert>
  if (!tickets.data || !form.data || !profile.data) return <PageSpinner />

  const ticketNames = lines.map((line, index) => lineTicketName(line.ticketId, tickets.data.tickets, previews.data[index]))
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Heading id="txtCheckoutEventName" level={3}>{form.data.eventName}</Heading>
      <CheckoutForm
        eventId={eventId}
        lines={lines}
        ticketNames={ticketNames}
        previews={previews.data}
        currencyCode={tickets.data.currencyCode}
        questions={form.data.questions}
        profile={profile.data}
        pageTitle={PAGE_TITLE}
      />
    </Stack>
  )
  //#endregion
}
