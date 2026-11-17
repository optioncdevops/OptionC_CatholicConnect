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
