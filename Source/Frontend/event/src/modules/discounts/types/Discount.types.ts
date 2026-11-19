import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

/** One page of the discounts of an event with the event header the page and the form need (`Discount/GetDiscounts`). */
export interface DiscountPage extends PagedResult<Discount> {
  eventName: string
  /** True when the event is Completed: every write is refused (409), the page is read only. */
  isCompleted: boolean
  /** False when the Discounts module is switched off in the Event Settings of the event: every write is refused (409), the page is read only. */
  isModuleEnabled: boolean
  totalPages: number
}

/** A discount of an event (`Event.Discount`), a list row and the answer of `Discount/GetDiscountById`; the fields of the other offer types are `null`. */
export interface Discount {
  id: number
  code: string
  ticketId: number
  ticketName: string
  /** 1 Buy X Get Y Free, 2 Reduction, 3 Percentage. */
  offerType: number
  buyQuantity: number | null
  getQuantity: number | null
  /** The amount of a reduction (offer 2) or the percentage (offer 3). */
  value: number | null
  /** Offers 2 and 3: 1 All Tickets, 2 Specific Tickets, 3 Ticket Range. */
  appliesTo: number | null
  /** The numbers of appliesTo 2 (`1,2,5`) or the range of appliesTo 3 (`1-10`). */
  ticketNumbers: string | null
  validFrom: string | null
  validTo: string | null
  usageLimit: number | null
}

/** The query of the discount list: the event and the page, sort (`code`) and search (start of the code). */
export interface DiscountQuery extends PageQuery {
  eventId: number
}

/** A ticket of the event for the Ticket select (`Discount/GetDiscountTickets`). */
export interface DiscountTicket {
  id: number
  name: string
  isPaid: boolean
  price: number
  quantity: number
}

/** The body of `Discount/SaveDiscount` and `Discount/UpdateDiscount`; the event and the discount ids travel in the query string. */
export interface DiscountInput {
  ticketId: number
  code: string
  offerType: number
  buyQuantity: number | null
  getQuantity: number | null
  value: number | null
  appliesTo: number | null
  ticketNumbers: string | null
  validFrom: string | null
  validTo: string | null
  usageLimit: number | null
}

/** The values of the discount form; the ticket, the offer type and applies-to are the texts of the selects, an empty date is `''`. */
export interface DiscountFormValues {
  ticketId: string
  code: string
  offerType: string
  buyQuantity?: number
  getQuantity?: number
  value?: number
  appliesTo: string
  ticketNumbers: string
  validFrom: string
  validTo: string
  usageLimit?: number
}

/** The query of the staff price preview (`Discount/GetPricePreview`). */
export interface PricePreviewQuery {
  eventId: number
  ticketId: number
  quantity: number
}

/** The answer of the price preview: what an order of `quantity` tickets costs and the discount codes that applied (`null` when none did). */
export interface PricePreview {
  result: number
  ticketName: string
  unitPrice: number
  quantity: number
  ticketAmount: number
  discountAmount: number
  totalAmount: number
  discountCodes: string | null
}

/** One choice of a fixed list of the API (offer type, applies to): the value as text and its label. */
export interface DiscountChoice {
  value: string
  label: string
}

/** The edit identity in the router state of `/add-discount` (the event only) and `/edit-discount` (the event and the discount). */
export interface DiscountFormState {
  eventId: number
  id?: number
}

/** An event of the picker (`Event/GetEvents`, all tabs): the id, the name, the start date and the phase are read. */
export interface DiscountEventPick {
  id: number
  name: string
  startDate: string
  /** Ongoing, Upcoming or Past, computed by the API from the dates. */
  phase: string
}

/** The query of the event picker: every event (tab 0), searched by the start of the name, sorted by name. */
export interface DiscountEventPickQuery extends PageQuery {
  tab: 0
}
