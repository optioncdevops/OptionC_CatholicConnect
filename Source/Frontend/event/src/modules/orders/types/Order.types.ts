import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

/** A booking of the orders list (`Order/GetOrders`, `OrderResult` of the Event API). The booking time is UTC. */
export interface Order {
  id: number
  bookingCode: string
  buyerName: string
  buyerEmail: string
  /** The names of the tickets of the booking. */
  tickets: string
  ticketCount: number
  bookedAt: string
  totalAmount: number
  discountCodes: string | null
  /** BookingStatus: 1 Pending Payment, 2 Confirmed, 3 Cancelled. */
  status: number
}

/** One page of the orders of an event with the event header (`OrderPage`). */
export interface OrderPage extends PagedResult<Order> {
  eventName: string
  /** True when the event is Completed. */
  isCompleted: boolean
}

/** The query of the orders list: the event and the page, sort (`createdAt`, `buyer`, `amount`) and search (start of the booking code or the buyer's e-mail). */
export interface OrderQuery extends PageQuery {
  eventId: number
}

/** An event of the picker (`Event/GetEvents`, all tabs): the id, the name, the start date and the phase are read. */
export interface OrderEventPick {
  id: number
  name: string
  startDate: string
  /** Ongoing, Upcoming or Past, computed by the API from the dates. */
  phase: string
}

/** The query of the event picker: every event (tab 0), searched by the start of the name, sorted by name. */
export interface OrderEventPickQuery extends PageQuery {
  tab: 0
}
