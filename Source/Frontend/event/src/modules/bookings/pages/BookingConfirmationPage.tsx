import { CreditCard, Ticket } from '@app/components/icons/fontAwesome'
import { useState } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, EmptyState, Icon, PageSpinner, PrimaryCard } from '@app/components/ui'
import { BookingItems } from '../components/BookingItems'
import { useBooking } from '../hooks/useBookings'
import { bookingStatusLabel, bookingStatusTone, eventStartText, hasTickets, isPendingPayment } from '../utils/bookingUtils'
import { parseBookingState } from '../validators/Booking.validator'
import { CardPaymentModal } from './partials/CardPaymentModal'

const PAGE_TITLE = 'Booking Confirmation'

/**
 * Booking Confirmation (`/booking-confirmation`): one booking of the signed-in participant, the id in the router state (rule F-22). It shows the booking
 * code, the event, the ticket lines with their discounts, the totals and the status. A booking that waits for payment offers Pay Now, which opens the card payment dialog; the API's answers are shown unchanged and the booking shows its new status once it is paid.
 */
export default function BookingConfirmationPage() {
  //#region Hooks
  const location = useLocation()
  const navigate = useNavigate()
  const bookingState = parseBookingState(location.state)
  const booking = useBooking(bookingState?.id ?? 0)
  //#endregion

  //#region States
  const [paying, setPaying] = useState(false)
  //#endregion

  //#region Handlers
  const goToMyEvents = () => { void navigate('/my-events') }
  const openTickets = (id: number) => { void navigate('/booking-tickets', { state: { id } }) }

  const paid = () => { setPaying(false) }
  //#endregion

  //#region Render
  if (!bookingState) {
    return (
      <Stack gap={4}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
        <EmptyState title="No Booking Selected" description="Open a booking from my events." action={<Button id="btnGoToMyEvents" onClick={goToMyEvents}>My Events</Button>} />
      </Stack>
    )
  }
  if (booking.isLoading) return <PageSpinner />
  if (booking.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(booking.error)}</Alert>
  if (!booking.data) return <PageSpinner />

  const data = booking.data
  return (
    <Stack gap={4}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <>
            <Button id="btnMyEvents" variant="outline" onClick={goToMyEvents}>My Events</Button>
            <Show when={hasTickets(data)}>
              <Button id="btnViewTickets" startIcon={<Icon as={Ticket} />} onClick={() => { openTickets(data.id) }}>View Tickets</Button>
            </Show>
            <Show when={isPendingPayment(data)}>
              <Button id="btnPayNow" startIcon={<Icon as={CreditCard} />} onClick={() => { setPaying(true) }}>Pay Now</Button>
            </Show>
          </>
        }
      />
      <PrimaryCard title={data.eventName}>
        <Grid cols={3}>
          <Fact id="txtBookingCode" label="Booking Code" value={data.bookingCode} />
          <Fact id="txtBookingEventStart" label="Starts" value={eventStartText(data)} />
          <Fact id="txtBookingStatus" label="Status" value={<Badge tone={bookingStatusTone(data.status)} dot>{bookingStatusLabel(data.status)}</Badge>} />
          <Fact id="txtBookingParticipantEmail" label="Booked By" value={data.participantEmail} />
        </Grid>
      </PrimaryCard>
      <BookingItems items={data.items} ticketAmount={data.ticketAmount} discountAmount={data.discountAmount} totalAmount={data.totalAmount} />
      <Show when={paying}>
        <CardPaymentModal bookingId={data.id} totalAmount={data.totalAmount} pageTitle={PAGE_TITLE} onPaid={paid} onClose={() => { setPaying(false) }} />
      </Show>
    </Stack>
  )
  //#endregion
}
