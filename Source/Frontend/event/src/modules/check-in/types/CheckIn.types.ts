import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

/** An attendee of an event as the check-in list shows it (`AttendeeRow` of `CheckIn/GetCheckIns`); the times are UTC without a zone suffix. */
export interface CheckInAttendee {
  id: number
  attendeeCode: string
  ticketId: number
  ticketName: string
  ticketNumber: number
  isPaid: boolean
  firstName: string
  lastName: string
  email: string | null
  /** 1 booked by a participant, 2 added by staff, 3 imported. */
  source: number
  /** Null: not checked in. */
  checkedInAt: string | null
  createdAt: string
}

/** One page of the attendees of an event with the event header the page needs (`AttendeePage`). */
export interface CheckInPage extends PagedResult<CheckInAttendee> {
  eventName: string
  /** True when the event is Completed: check in and undo are refused (409), the page is read only. */
  isCompleted: boolean
  totalPages: number
  /** The registration questions of the event in the order of the form: the list shows one column per question. */
  questions: { id: number; label: string }[]
  /** The answers of the attendees of this page. */
  answers: { attendeeId: number; questionId: number; answer: string }[]
}

/** The query of the check-in list: the event, the page, sort (`name`, `ticket`, `email`, `checkedInAt`), search (start of name, e-mail or code) and the status filter. */
export interface CheckInQuery extends PageQuery {
  eventId: number
  /** True: checked in; false: not checked in; missing: all. */
  checkedIn?: boolean
}

/** The body of `CheckIn/CheckIn`; the event travels in the query string. */
export interface CheckInCodeInput {
  attendeeCode: string
}

/** An event of the picker (`Event/GetEvents`, all tabs): the id, the name, the start date and the phase are read. */
export interface CheckInEventPick {
  id: number
  name: string
  startDate: string
  /** Ongoing, Upcoming or Past, computed by the API from the dates. */
  phase: string
}

/** The query of the event picker: every event (tab 0) or the ongoing ones (tab 1), searched by the start of the name, sorted by name. */
export interface CheckInEventPickQuery extends PageQuery {
  /** 0 every event, 1 the events that are happening now (the API derives it from the dates). */
  tab: 0 | 1
}
