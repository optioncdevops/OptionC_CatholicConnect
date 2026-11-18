import { Row, Stack, Text } from '@app/components/layout'
import { QrCode, TertiaryCard } from '@app/components/ui'
import { idToText } from '@app/utilities/valueConvert'
import type { BookingAttendee, BookingDetail } from '../types/Booking.types'
import { eventStartText, ticketPassTitle } from '../utils/bookingUtils'

export interface TicketPassProps {
  booking: Pick<BookingDetail, 'eventName' | 'bookingCode' | 'eventStartDate' | 'eventStartTime' | 'timeZoneId'>
  attendee: BookingAttendee
}

/** One ticket of a booking, as the legacy ticket sheet showed it: the event, when it starts, the ticket and its holder, the booking code and a QR code of the attendee code. */
export function TicketPass({ booking, attendee }: TicketPassProps) {
  //#region Render
  const key = idToText(attendee.id)
  return (
    <TertiaryCard id={`cardTicket${key}`}>
      <Row justify="between" align="start" gap={4}>
        <Stack gap={1}>
          <Text id={`txtTicket${key}Event`} weight="semibold">{booking.eventName}</Text>
          <Text id={`txtTicket${key}Start`} size="xs" tone="muted">{eventStartText(booking)}</Text>
          <Text id={`txtTicket${key}Name`} weight="medium">{ticketPassTitle(attendee)}</Text>
          <Text id={`txtTicket${key}Holder`}>{`${attendee.firstName} ${attendee.lastName}`}</Text>
          <Text id={`txtTicket${key}Booking`} size="xs" tone="muted">{`Booking ${booking.bookingCode}`}</Text>
          <Text id={`txtTicket${key}Code`} size="xs" tone="muted">{`Ticket Code ${attendee.attendeeCode}`}</Text>
        </Stack>
        <QrCode id={`imgTicketQr${key}`} value={attendee.attendeeCode} label={`QR Code Of Ticket ${attendee.attendeeCode}`} />
      </Row>
    </TertiaryCard>
  )
  //#endregion
}
