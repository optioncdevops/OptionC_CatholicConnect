import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

/** One page of the attendees of an event with the event header the page needs (`Attendee/GetAttendees`). */
export interface AttendeePage extends PagedResult<AttendeeRow> {
  eventName: string
  /** True when the event is Completed: every write is refused (409), the page is read only. */
  isCompleted: boolean
  totalPages: number
  /** The registration questions of the event in the order of the form: the list shows one column per question. */
  questions: { id: number; label: string }[]
  /** The answers of the attendees of this page. */
  answers: { attendeeId: number; questionId: number; answer: string }[]
}

/** An attendee of an event, a list row. `source`: 1 booked by a participant, 2 added by staff, 3 imported. */
export interface AttendeeRow {
  id: number
  /** The check-in code (`AT` and 10 characters). */
  attendeeCode: string
  ticketId: number
  ticketName: string
  ticketNumber: number
  isPaid: boolean
  firstName: string
  lastName: string
  email: string | null
  source: number
  /** The check-in moment (UTC, no zone suffix); null when not checked in. */
  checkedInAt: string | null
  createdAt: string
}

/** The query of the attendee list: the event, the page, sort (`name`, `ticket`, `email`, `checkedInAt`), search and the two filters. */
export interface AttendeeQuery extends PageQuery {
  eventId: number
  ticketId?: number
  isPaid?: boolean
}

/** The answer of a registration question. */
export interface AttendeeAnswer {
  questionId: number
  answer: string
}

/** A registration question of the event: `inputType` 1 Text, 2 Radio Button, 3 Dropdown, 4 Date, 5 Email, 6 Phone, 7 Number; `options` comma separated for 2 and 3. */
export interface AttendeeQuestion {
  id: number
  label: string
  inputType: number
  options: string | null
  isRequired: boolean
  sortOrder: number
}

/** A live ticket of the event; `quantity` 0 is unlimited. */
export interface AttendeeTicket {
  id: number
  name: string
  isPaid: boolean
  price: number
  quantity: number
}

/** The saved attendee with the answers. */
export interface AttendeeWithAnswers extends AttendeeRow {
  answers: AttendeeAnswer[]
}

/** The answer of `Attendee/GetAttendeeById`; `attendee` is null for `id=0` (the blank add form). */
export interface AttendeeDetail {
  eventName: string
  isCompleted: boolean
  attendee: AttendeeWithAnswers | null
  questions: AttendeeQuestion[]
  tickets: AttendeeTicket[]
}

/** The body of `Attendee/SaveAttendee` (with `ticketId`) and `Attendee/UpdateAttendee` (without it). */
export interface AttendeeInput {
  ticketId?: number
  firstName: string
  lastName: string
  email: string | null
  answers: AttendeeAnswer[]
}

/** The values of the attendee form; `answers` holds one text per question, in the order of the questions. */
export interface AttendeeFormValues {
  ticketId: string
  firstName: string
  lastName: string
  email: string
  answers: string[]
}

/** The router state of `/add-attendee` (the event only), `/edit-attendee` (the event and the attendee) and `/import-attendees` (the event). */
export interface AttendeeFormState {
  eventId: number
  id?: number
}

/** The answer of `Attendee/ImportAttendees` (201). */
export interface ImportResult {
  importedCount: number
  /** Rows whose e-mail is already used in the event or twice in the file: a warning, not an error. */
  duplicateEmailCount: number
}

/** One row error of a refused import (422); `row` is the worksheet row number, the header is row 1. */
export interface ImportRowError {
  row: number
  message: string
}

/** The outcome of an import shown in step 3: the counts of a success, or the message and the rows of a refusal. */
export interface ImportOutcome {
  result?: ImportResult
  failureMessage?: string
  rowErrors: ImportRowError[]
}

/** An event of the picker (`Event/GetEvents`, all tabs): the id, the name, the start date and the phase are read. */
export interface AttendeeEventPick {
  id: number
  name: string
  startDate: string
  /** Ongoing, Upcoming or Past, computed by the API from the dates. */
  phase: string
}

/** The query of the event picker: every event (tab 0), searched by the start of the name, sorted by name. */
export interface AttendeeEventPickQuery extends PageQuery {
  tab: 0 | 1
}
