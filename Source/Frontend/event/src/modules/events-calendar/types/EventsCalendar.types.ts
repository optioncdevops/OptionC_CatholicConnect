/** One event of the calendar (`Dashboard/GetCalendar`); the dates are in the time zone of the event (ISO text without an offset). */
export interface CalendarEntry {
  id: number
  name: string
  startsAt: string
  endsAt: string
  locationName: string
  eventTypeName: string | null
  statusName: string
  categoryName: string
}

/** One cover image of an event (the file itself is read through `EventFile/GetEventImage`); the first one is the cover. */
export interface CalendarEventImage {
  id: number
}

/** What the details card of a calendar event needs beyond the calendar entry (`Event/GetEventById`): the description, the cover images and the organizer logo. */
export interface CalendarEventDetail {
  description: string
  images: CalendarEventImage[]
  /** 0 Offline, 1 Online. */
  modeOfEvent: number
  numberOfParticipants: number
  coordinatorName: string
  /** The stored file name of the organizer logo; none when the event has no logo. It is the picture of the card when the event has no cover image. */
  organizerLogoFileName: string | null
}
