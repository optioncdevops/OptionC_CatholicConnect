import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/form'
import { formatDateTime, todayIsoDate } from '@app/utilities/dateFormat'
import { formatAmount } from '@app/utilities/format'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { Ticket, TicketChoice, TicketEventPick, TicketEventPickQuery, TicketFormState, TicketFormValues, TicketInput, TicketPage, TicketQuery, TicketType } from '../types/Ticket.types'
import { TICKET_FIELD_LIMITS, TICKET_PRICING } from '../validators/Ticket.validator'
import { eventPickLabel } from '@modules/event-context'

/** The page size of the server search of the event picker. */
export const TICKET_PICK_PAGE_SIZE = 25

/** The Free / Paid choice of the form, in the order shown. */
export const TICKET_PRICING_CHOICES: readonly TicketChoice[] = [
  { value: TICKET_PRICING.free, label: 'Free', id: 'rdoTicketPricingFree' },
  { value: TICKET_PRICING.paid, label: 'Paid', id: 'rdoTicketPricingPaid' },
]

/** The id of the event in the address (`?eventId=12`), or `undefined` when there is none or it is not a positive whole number. */
export const eventIdFromQuery = (value: string | null): number | undefined => toPositiveInt(value)

/** The address of the ticket list of an event. */
/** The places the other tickets of the event already use (the sum of their limited quantities; 0 is unlimited and uses none), leaving out the ticket being edited. The API checks the same sum. */
export const usedPlaces = (tickets: readonly Ticket[], editedId?: number): number =>
  tickets.filter((ticket) => ticket.id !== editedId && ticket.quantity > 0).reduce((sum, ticket) => sum + ticket.quantity, 0)

export const ticketListPath = (eventId: number): string => `/tickets?eventId=${String(eventId)}`

/** The edit identity of the router state, or `undefined` when the state holds no valid event (a page opened without the list). */
export const toTicketFormState = (state: unknown): TicketFormState | undefined => {
  const value = state as Partial<TicketFormState> | null | undefined
  const eventId = toPositiveInt(idToText(value?.eventId))
  if (eventId === undefined) return undefined
  return { eventId, id: toPositiveInt(idToText(value?.id)) }
}

/** The query of the ticket list from the event and the table state (sort keys `name`, `price`, `salesStart`). */
export const toTicketQuery = (eventId: number | undefined, state: TableState): TicketQuery => ({
  eventId: eventId ?? 0,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The query of the event picker: every event, searched by the start of the typed name, the first page, by name. */
export const toTicketEventPickQuery = (search: string): TicketEventPickQuery => ({
  tab: 0,
  pageNumber: 1,
  pageSize: TICKET_PICK_PAGE_SIZE,
  search: emptyToUndefined(search),
  sortBy: 'name',
  sortDescending: false,
})

/** The events of the search as the options of a select (the id as text). */
export const toTicketEventOptions = (items: readonly TicketEventPick[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: eventPickLabel(item) }))

/** The ticket types as the options of a select (the id as text). */
export const toTicketTypeOptions = (items: readonly TicketType[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: item.name }))

/** The price of a ticket as the grid shows it: `Free` for a free ticket, else the amount. */
export const priceText = (ticket: Ticket, currencyCode = ''): string => (ticket.isPaid ? `${formatAmount(ticket.price)} ${currencyCode}`.trim() : 'Free')

/** The available quantity as the grid shows it: `Unlimited` for 0. */
export const quantityText = (ticket: Ticket): string => (ticket.quantity === 0 ? 'Unlimited' : String(ticket.quantity))

/** The sales period as the grid shows it (`20 Nov 2026, 09:00 - 21 Nov 2026, 09:00`), in the time zone of the event. */
export const salesPeriodText = (ticket: Ticket): string =>
  `${formatDateTime(`${ticket.salesStartDate}T${ticket.salesStartTime}`)} - ${formatDateTime(`${ticket.salesEndDate}T${ticket.salesEndTime}`)}`

/** The tickets per order as the grid shows them (`1 - 10`). */
export const perOrderText = (ticket: Ticket): string => `${String(ticket.minPerOrder)} - ${String(ticket.maxPerOrder)}`

/** The time of day an offered sales period starts at: the start of today. */
const SALES_DAY_START = '00:00'

/**
 * A new form: a free ticket, one to ten tickets per order and no type. Given the event it starts from it, so nothing the event already says is typed
 * again: the quantity is the number of participants, sales run from today until the event ends, and the organiser changes only what differs.
 */
export const emptyTicket = (event?: Pick<TicketPage, 'numberOfParticipants' | 'eventEndDate' | 'eventEndTime'>): TicketFormValues => ({
  ticketTypeId: '',
  isPaid: TICKET_PRICING.free,
  quantity: event?.numberOfParticipants ?? TICKET_FIELD_LIMITS.quantityMin,
  description: '',
  salesStartDate: event ? todayIsoDate() : '',
  salesStartTime: event ? SALES_DAY_START : '',
  salesEndDate: event?.eventEndDate ?? '',
  salesEndTime: event?.eventEndTime ?? '',
  minPerOrder: TICKET_FIELD_LIMITS.perOrderMin,
  maxPerOrder: TICKET_FIELD_LIMITS.perOrderDefaultMax,
})

/** Fills the edit form from the API ticket. */
export const toFormValues = (ticket: Ticket): TicketFormValues => ({
  ticketTypeId: idToText(ticket.ticketTypeId),
  isPaid: ticket.isPaid ? TICKET_PRICING.paid : TICKET_PRICING.free,
  price: ticket.isPaid ? ticket.price : undefined,
  quantity: ticket.quantity,
  description: ticket.description ?? '',
  salesStartDate: ticket.salesStartDate,
  salesStartTime: ticket.salesStartTime,
  salesEndDate: ticket.salesEndDate,
  salesEndTime: ticket.salesEndTime,
  minPerOrder: ticket.minPerOrder,
  maxPerOrder: ticket.maxPerOrder,
})

/** The body of an add or an update; a free ticket sends the price 0 (the API stores 0 whatever is sent). */
export const toInput = (values: TicketFormValues): TicketInput => {
  const isPaid = values.isPaid === TICKET_PRICING.paid
  return {
    ticketTypeId: toPositiveInt(values.ticketTypeId) ?? 0,
    isPaid,
    price: isPaid ? (values.price ?? 0) : 0,
    quantity: values.quantity ?? 0,
    description: emptyToUndefined(values.description) ?? null,
    salesStartDate: values.salesStartDate,
    salesStartTime: values.salesStartTime,
    salesEndDate: values.salesEndDate,
    salesEndTime: values.salesEndTime,
    minPerOrder: values.minPerOrder ?? TICKET_FIELD_LIMITS.perOrderMin,
    maxPerOrder: values.maxPerOrder ?? TICKET_FIELD_LIMITS.perOrderMin,
  }
}
