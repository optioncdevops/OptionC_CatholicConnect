import { CreditCard, Ticket } from '@app/components/icons/fontAwesome'
import { useState } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Fact, Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, EmptyState, Icon, PageSpinner, PrimaryCard } from '@app/components/ui'
import { BookingItems } from '../components/BookingItems'
import { useBooking, useStartPayment } from '../hooks/useBookings'
import { bookingStatusLabel, bookingStatusTone, eventStartText, hasTickets, isPendingPayment } from '../utils/bookingUtils'
import type { PaymentOutcome } from '../types/Booking.types'
import { parseBookingState } from '../validators/Booking.validator'
import { PaymentModal } from './partials/PaymentModal'

const PAGE_TITLE = 'Booking Confirmation'

/**
 * Booking Confirmation (`/booking-confirmation`): one booking of the signed-in participant, the id in the router state (rule F-22). It shows the booking
 * code, the event, the ticket lines with their discounts, the totals and the status. A booking that waits for payment offers Pay Now, which asks the API to
 * start the payment, opens the provider's payment page in a window (as the legacy portal did) and shows the API's answers unchanged; the return page inside that
 * window tells the API what the provider sent back, and this page then reads the booking again.
 */
export default function BookingConfirmationPage() {
  //#region Hooks
  const location = useLocation()
  const navigate = useNavigate()
  const bookingState = parseBookingState(location.state)
  const booking = useBooking(bookingState?.id ?? 0)
  const pay = useStartPayment()
  //#endregion

  //#region States
  const [paymentUrl, setPaymentUrl] = useState<string | null>(null)
  //#endregion

  //#region Handlers
  const goToMyEvents = () => { void navigate('/my-events') }
  const openTickets = (id: number) => { void navigate('/booking-tickets', { state: { id } }) }

  const payNow = (id: number) => {
    pay.mutate(id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setPaymentUrl(result.data)
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const paymentFinished = (outcome: PaymentOutcome) => {
    setPaymentUrl(null)
    notify.result(PAGE_TITLE, outcome)
    void booking.refetch()
  }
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
              <Button id="btnPayNow" startIcon={<Icon as={CreditCard} />} loading={pay.isPending} onClick={() => { payNow(data.id) }}>Pay Now</Button>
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
      <PaymentModal url={paymentUrl} onClose={() => { setPaymentUrl(null) }} onOutcome={paymentFinished} />
    </Stack>
  )
  //#endregion
}
