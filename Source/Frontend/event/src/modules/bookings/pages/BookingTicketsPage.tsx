import { Printer } from '@app/components/icons/fontAwesome'
import { useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon, PageSpinner } from '@app/components/ui'
import { printPage } from '@app/utilities/printPage'
import { TicketPass } from '../components/TicketPass'
import { useBooking } from '../hooks/useBookings'
import { hasTickets } from '../utils/bookingUtils'
import { parseBookingState } from '../validators/Booking.validator'

const PAGE_TITLE = 'Tickets'

/**
 * Tickets (`/booking-tickets`): the tickets of one Confirmed booking of the signed-in participant, the id in the router state (rule F-22), one pass per attendee with
 * a QR code. Print Tickets opens the print dialog (Save As PDF gives the legacy "Download Ticket"); in print only the tickets are shown.
 */
export default function BookingTicketsPage() {
  //#region Hooks
  const location = useLocation()
  const navigate = useNavigate()
  const bookingState = parseBookingState(location.state)
  const booking = useBooking(bookingState?.id ?? 0)
  //#endregion

  //#region Handlers
  const goToMyEvents = () => { void navigate('/my-events') }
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
            <Button id="btnPrintTickets" startIcon={<Icon as={Printer} />} disabled={!hasTickets(data)} onClick={printPage}>Print Tickets</Button>
          </>
        }
      />
      {hasTickets(data) ? (
        <Stack gap={4}>
          {data.attendees.map((attendee) => <TicketPass key={attendee.id} booking={data} attendee={attendee} />)}
        </Stack>
      ) : (
        <EmptyState title="No Tickets Yet" description="The tickets are issued when the booking is confirmed." />
      )}
    </Stack>
  )
  //#endregion
}
