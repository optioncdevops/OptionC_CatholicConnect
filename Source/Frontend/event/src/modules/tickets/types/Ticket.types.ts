import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

/**
 * One page of the tickets of an event with the event header the page and the form need (`Ticket/GetTickets`): the event end and time zone bound
 * the sales dates, the number of participants bounds the limited quantities.
 */
export interface TicketPage extends PagedResult<Ticket> {
  eventName: string
  /** True when the event is Completed: every write is refused (409), the page is read only. */
  isCompleted: boolean
  /** False when the Registration Form module is switched off in the Event Settings of the event: every write is refused (409), the page is read only. */
  isModuleEnabled: boolean
  totalPages: number
  numberOfParticipants: number
  /** The end of the event (`yyyy-MM-dd` and `HH:mm`) in its own time zone: the last moment a sale can end. */
  eventEndDate: string
  eventEndTime: string
  timeZoneId: string
}

/** A ticket of an event (`Event.Ticket`), a list row and the answer of `Ticket/GetTicketById`. The sales dates are in the time zone of the event. */
export interface Ticket {
  id: number
  /** The name of the ticket type (the ticket is identified by its type). */
  name: string
  isPaid: boolean
  /** The price; 0 for a free ticket. */
  price: number
  /** The available quantity; 0 is unlimited. */
  quantity: number
  ticketTypeId: number
  description: string | null
  salesStartDate: string
  salesStartTime: string
  salesEndDate: string
  salesEndTime: string
  minPerOrder: number
  maxPerOrder: number
  /** The code the server generated; it never changes. */
  barcode: string
  /** The tickets sold: the attendees of the bookings that are not cancelled (the list only; 0 on the edit form). */
  soldCount: number
}

/** The query of the ticket list: the event and the page, sort (`name`, `price`, `salesStart`) and search (start of the name). */
export interface TicketQuery extends PageQuery {
  eventId: number
}

/** The body of `Ticket/SaveTicket` and `Ticket/UpdateTicket`; the event and the ticket ids travel in the query string. */
export interface TicketInput {
  ticketTypeId: number
  isPaid: boolean
  price: number
  quantity: number
  description: string | null
  salesStartDate: string
  salesStartTime: string
  salesEndDate: string
  salesEndTime: string
  minPerOrder: number
  maxPerOrder: number
}

/** The values of the ticket form; the ticket type and the Free / Paid choice are the texts of the select and the radio group. */
export interface TicketFormValues {
  ticketTypeId: string
  isPaid: string
  price?: number
  quantity?: number
  description: string
  salesStartDate: string
  salesStartTime: string
  salesEndDate: string
  salesEndTime: string
  minPerOrder?: number
  maxPerOrder?: number
}

/** A ticket type of the parish (`Ticket/GetTicketTypes`). */
export interface TicketType {
  id: number
  name: string
}

/** One choice of a fixed list: the value as text, its label and the control id. */
export interface TicketChoice {
  value: string
  label: string
  id: string
}

/** The edit identity in the router state of `/add-ticket` (the event only) and `/edit-ticket` (the event and the ticket). */
export interface TicketFormState {
  eventId: number
  id?: number
}

/** An event of the picker (`Event/GetEvents`, all tabs): the id, the name, the start date and the phase are read. */
export interface TicketEventPick {
  id: number
  name: string
  startDate: string
  /** Ongoing, Upcoming or Past, computed by the API from the dates. */
  phase: string
}

/** The query of the event picker: every event (tab 0), searched by the start of the name, sorted by name. */
export interface TicketEventPickQuery extends PageQuery {
  tab: 0
}
