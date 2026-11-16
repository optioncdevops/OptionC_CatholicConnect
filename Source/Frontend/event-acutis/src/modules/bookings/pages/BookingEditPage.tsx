import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Heading, PageHeader, Stack } from '@app/components/layout'
import { Alert, Button, EmptyState, PageSpinner } from '@app/components/ui'
import { BookingItems } from '../components/BookingItems'
import { useBooking } from '../hooks/useBookings'
import { canEditDetails } from '../utils/bookingUtils'
import { parseBookingState } from '../validators/Booking.validator'
import { EditDetailsForm } from './partials/EditDetailsForm'

const PAGE_TITLE = 'Edit My Details'

/**
 * Edit My Details (`/edit-my-details`): the names, e-mails and answers of the attendees of one booking of the signed-in participant, the id in the
 * router state (rule F-22). The tickets and amounts are shown read only. A Completed event cannot be edited: the page returns to My Events.
 */
export default function BookingEditPage() {
  //#region Hooks
  const location = useLocation()
  const navigate = useNavigate()
  const bookingState = parseBookingState(location.state)
  const booking = useBooking(bookingState?.id ?? 0)
  //#endregion

  //#region Render
  if (!bookingState) {
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
        <EmptyState title="No Booking Selected" description="Open a booking from My Events." action={<Button id="btnGoToMyEvents" onClick={() => { void navigate('/my-events') }}>My Events</Button>} />
      </Stack>
    )
  }
  if (booking.isLoading) return <PageSpinner />
  if (booking.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(booking.error)}</Alert>
  if (!booking.data) return <PageSpinner />

  const data = booking.data
  if (!canEditDetails(data)) return <Navigate to="/my-events" replace />
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Heading id="txtEditMyDetailsEventName" level={3}>{data.eventName}</Heading>
      <BookingItems items={data.items} ticketAmount={data.ticketAmount} discountAmount={data.discountAmount} totalAmount={data.totalAmount} />
      <EditDetailsForm key={data.id} booking={data} pageTitle={PAGE_TITLE} />
    </Stack>
  )
  //#endregion
}
