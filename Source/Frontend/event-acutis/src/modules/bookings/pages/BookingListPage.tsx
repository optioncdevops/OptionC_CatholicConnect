import { useMemo, useState } from 'react'
import { ClipboardList, Eye, Pencil, Ticket, Video } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { useMyBookings } from '../hooks/useBookings'
import type { BookingState, MyBooking } from '../types/Booking.types'
import { amountText, bookingStatusLabel, bookingStatusTone, canEditDetails, eventStartText, hasLiveStreams, hasSurveys, hasTickets, toBookingQuery } from '../utils/bookingUtils'

const PAGE_TITLE = 'My Events'

/**
 * My Events (`/my-events`): the bookings of the signed-in participant, newest first, paged on the server. A row opens the booking (View) or, while the
 * event is not Completed, Edit My Details; both carry the booking id in the router state (rule F-22). A participant whose email is not verified yet sees a notice with a Verify Email button (the only way into `/verify-email`).
 */
export default function BookingListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const user = useSession((s) => s.user)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [verifyDismissed, setVerifyDismissed] = useState(false)
  const { data, isLoading, isFetching, error } = useMyBookings(toBookingQuery(state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MyBooking>[]>(() => [
    { id: 'bookingCode', header: 'Booking Code', accessorKey: 'bookingCode', enableSorting: false },
    { id: 'eventName', header: 'Event', accessorKey: 'eventName', enableSorting: false },
    { id: 'eventStart', header: 'Starts', accessorFn: (row) => eventStartText(row), enableSorting: false },
    { id: 'ticketCount', header: 'Tickets', accessorKey: 'ticketCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'totalAmount', header: 'Total', accessorFn: (row) => amountText(row.totalAmount), enableSorting: false, meta: { align: 'right' } },
    { id: 'status', header: 'Status', accessorFn: (row) => bookingStatusLabel(row.status), enableSorting: false, cell: ({ row }) => <Badge tone={bookingStatusTone(row.original.status)} dot>{bookingStatusLabel(row.original.status)}</Badge> },
    actionsColumn<MyBooking>((row) => {
      const bookingState: BookingState = { id: row.id }
      const view = { key: 'view', id: 'menuItemViewBooking', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/booking-confirmation', { state: bookingState }) } }
      const edit = { key: 'edit', id: 'menuItemEditMyDetails', label: 'Edit My Details', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-my-details', { state: bookingState }) } }
      const tickets = { key: 'tickets', id: 'menuItemMyTickets', label: 'Tickets', icon: <Icon as={Ticket} />, onSelect: () => { void navigate('/booking-tickets', { state: bookingState }) } }
      const surveys = { key: 'surveys', id: 'menuItemMySurveys', label: 'Surveys', icon: <Icon as={ClipboardList} />, onSelect: () => { void navigate('/my-surveys', { state: { bookingId: row.id } }) } }
      const liveStreams = { key: 'liveStreams', id: 'menuItemMyLiveStreams', label: 'Live Streams', icon: <Icon as={Video} />, onSelect: () => { void navigate('/my-live-streams', { state: { bookingId: row.id } }) } }
      const viewed = hasTickets(row) ? [view, tickets] : [view]
      const items = canEditDetails(row) ? [...viewed, edit] : viewed
      const withSurveys = hasSurveys(row) ? [...items, surveys] : items
      return hasLiveStreams(row) ? [...withSurveys, liveStreams] : withSurveys
    }),
  ], [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={user !== null && !user.emailVerified && !verifyDismissed}>
        <Alert tone="info" title="Verify Your Email Address">
          <Stack gap={2}>
            <Text>Your tickets are booked. Verifying your email is optional: it lets us reach you if an event changes.</Text>
            <Row gap={2}>
              <Button id="btnVerifyEmail" variant="outline" size="sm" onClick={() => { void navigate('/verify-email') }}>Verify Email</Button>
              <Button id="btnDismissVerifyEmail" variant="ghost" size="sm" onClick={() => { setVerifyDismissed(true) }}>Not Now</Button>
            </Row>
          </Stack>
        </Alert>
      </Show>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblMyBookings"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        emptyTitle="No Events Found"
        emptyDescription="Book tickets for an event and it will appear here."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
