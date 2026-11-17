import { CreditCard } from 'lucide-react'
import { useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Fact, Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, EmptyState, Icon, PageSpinner, PrimaryCard } from '@app/components/ui'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { BookingItems } from '../components/BookingItems'
import { useBooking, useStartPayment } from '../hooks/useBookings'
import { bookingStatusLabel, bookingStatusTone, eventStartText, isPendingPayment } from '../utils/bookingUtils'
import { parseBookingState } from '../validators/Booking.validator'

const PAGE_TITLE = 'Booking Confirmation'

/**
 * Booking Confirmation (`/booking-confirmation`): one booking of the signed-in participant, the id in the router state (rule F-22). It shows the booking
 * code, the event, the ticket lines with their discounts, the totals and the status. A booking that waits for payment offers Pay Now, which asks the API to
 * start the payment and shows the API's answer unchanged (the API refuses while no payment provider is set up).
 */
export default function BookingConfirmationPage() {
  //#region Hooks
  const location = useLocation()
  const navigate = useNavigate()
  const bookingState = parseBookingState(location.state)
  const booking = useBooking(bookingState?.id ?? 0)
  const pay = useStartPayment()
  //#endregion

  //#region Handlers
  const goToMyEvents = () => { void navigate('/my-events') }

  const payNow = (id: number) => {
    pay.mutate(id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        openInNewTab(result.data)
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Render
  if (!bookingState) {
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
        <EmptyState title="No Booking Selected" description="Open a booking from My Events." action={<Button id="btnGoToMyEvents" onClick={goToMyEvents}>My Events</Button>} />
      </Stack>
    )
  }
  if (booking.isLoading) return <PageSpinner />
  if (booking.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(booking.error)}</Alert>
  if (!booking.data) return <PageSpinner />

  const data = booking.data
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <>
            <Button id="btnMyEvents" variant="outline" onClick={goToMyEvents}>My Events</Button>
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
    </Stack>
  )
  //#endregion
}
