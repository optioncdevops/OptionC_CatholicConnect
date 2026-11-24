import { Heading, Stack, Text } from '@app/components/layout'
import { QrCode, TicketStub } from '@app/components/ui'
import { idToText } from '@app/utilities/valueConvert'
import type { BookingAttendee, BookingDetail } from '../types/Booking.types'
import { eventStartText, ticketPassTitle } from '../utils/bookingUtils'

export interface TicketPassProps {
  booking: Pick<BookingDetail, 'eventName' | 'bookingCode' | 'eventStartDate' | 'eventStartTime' | 'timeZoneId'>
  attendee: BookingAttendee
}

/** One ticket of a booking as an admission ticket: the event, when it starts, the ticket and its holder, the booking code and the ticket code on one side, the QR code of the attendee code on the other. */
export function TicketPass({ booking, attendee }: TicketPassProps) {
  //#region Render
  const key = idToText(attendee.id)
  return (
    <TicketStub id={`cardTicket${key}`} aside={<QrCode id={`imgTicketQr${key}`} value={attendee.attendeeCode} label={`QR Code Of Ticket ${attendee.attendeeCode}`} />}>
      <Stack gap={2}>
        <Heading id={`txtTicket${key}Event`} level={2}>{booking.eventName}</Heading>
        <Text id={`txtTicket${key}Start`} tone="muted">{eventStartText(booking)}</Text>
        <Text id={`txtTicket${key}Name`} size="lg" weight="semibold">{ticketPassTitle(attendee)}</Text>
        <Text id={`txtTicket${key}Holder`}>{`${attendee.firstName} ${attendee.lastName}`}</Text>
        <Text id={`txtTicket${key}Booking`} size="xs" tone="muted">{`Booking ${booking.bookingCode}`}</Text>
        <Text id={`txtTicket${key}Code`} size="xs" tone="muted">{`Ticket Code ${attendee.attendeeCode}`}</Text>
      </Stack>
    </TicketStub>
  )
  //#endregion
}
