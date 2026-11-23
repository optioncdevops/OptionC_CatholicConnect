import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/form'
import { formatDate } from '@app/utilities/dateFormat'
import { formatAmount } from '@app/utilities/format'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  Discount,
  DiscountChoice,
  DiscountEventPick,
  DiscountEventPickQuery,
  DiscountFormState,
  DiscountFormValues,
  DiscountInput,
  DiscountQuery,
  DiscountTicket,
  PricePreviewQuery,
} from '../types/Discount.types'
import { DISCOUNT_CODES } from '../validators/Discount.validator'
import { eventPickLabel } from '@modules/event-context'

/** The page size of the server search of the event picker. */
export const DISCOUNT_PICK_PAGE_SIZE = 25

/** The offer types of the API, in the order shown. */
export const OFFER_TYPES: readonly DiscountChoice[] = [
  { value: DISCOUNT_CODES.buyGetFree, label: 'Buy X Get Y Free' },
  { value: DISCOUNT_CODES.reduction, label: 'Reduction' },
  { value: DISCOUNT_CODES.percentage, label: 'Percentage' },
]

/** Who an offer of type Reduction or Percentage applies to, in the order shown. */
export const APPLIES_TO_CHOICES: readonly DiscountChoice[] = [
  { value: DISCOUNT_CODES.allTickets, label: 'All Tickets' },
  { value: DISCOUNT_CODES.specificTickets, label: 'Specific Tickets' },
  { value: DISCOUNT_CODES.ticketRange, label: 'Ticket Range' },
]

/** The id of the event in the address (`?eventId=12`), or `undefined` when there is none or it is not a positive whole number. */
export const eventIdFromQuery = (value: string | null): number | undefined => toPositiveInt(value)

/** The address of the discount list of an event. */
export const discountListPath = (eventId: number): string => `/discounts?eventId=${String(eventId)}`

/** The edit identity of the router state, or `undefined` when the state holds no valid event (a page opened without the list). */
export const toDiscountFormState = (state: unknown): DiscountFormState | undefined => {
  const value = state as Partial<DiscountFormState> | null | undefined
  const eventId = toPositiveInt(idToText(value?.eventId))
  if (eventId === undefined) return undefined
  return { eventId, id: toPositiveInt(idToText(value?.id)) }
}

/** The query of the discount list from the event and the table state (sort key `code`). */
export const toDiscountQuery = (eventId: number | undefined, state: TableState): DiscountQuery => ({
  eventId: eventId ?? 0,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The query of the event picker: every event, searched by the start of the typed name, the first page, by name. */
export const toDiscountEventPickQuery = (search: string): DiscountEventPickQuery => ({
  tab: 0,
  pageNumber: 1,
  pageSize: DISCOUNT_PICK_PAGE_SIZE,
  search: emptyToUndefined(search),
  sortBy: 'name',
  sortDescending: false,
})

/** The events of the search as the options of a select (the id as text). */
export const toDiscountEventOptions = (items: readonly DiscountEventPick[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: eventPickLabel(item) }))

/** The paid tickets of the event as the options of the Ticket select (a free ticket cannot have a discount); the id as text. */
export const toDiscountTicketOptions = (items: readonly DiscountTicket[] | undefined): Option[] =>
  (items ?? []).filter((item) => item.isPaid).map((item) => ({ value: idToText(item.id), label: `${item.name} (${String(item.price)})` }))

/** A fixed list as the options of a select. */
export const toChoiceOptions = (choices: readonly DiscountChoice[]): Option[] => choices.map((choice) => ({ value: choice.value, label: choice.label }))

/** The label of a code of a fixed list; `''` for an unknown or missing code. */
const labelOf = (choices: readonly DiscountChoice[], code: number | null): string => choices.find((choice) => choice.value === idToText(code))?.label ?? ''

/** The label of the offer type of a discount. */
export const offerLabel = (discount: Discount): string => labelOf(OFFER_TYPES, discount.offerType)

/** What the offer gives: `Buy 2 Get 1 Free` for offer 1, the amount for a reduction, the percentage (`15%`) for a percentage. */
export const valueText = (discount: Discount): string => {
  const offer = idToText(discount.offerType)
  if (offer === DISCOUNT_CODES.buyGetFree) return `Buy ${String(discount.buyQuantity ?? '')} Get ${String(discount.getQuantity ?? '')} Free`
  if (offer === DISCOUNT_CODES.percentage) return `${String(discount.value ?? '')}%`
  return discount.value === null ? '' : formatAmount(discount.value)
}

/** The tickets the offer covers: every number for offer 1 and `All Tickets`, else the numbers or the range. */
export const ticketNumberText = (discount: Discount): string => {
  const appliesTo = idToText(discount.appliesTo)
  if (appliesTo === DISCOUNT_CODES.specificTickets || appliesTo === DISCOUNT_CODES.ticketRange) return discount.ticketNumbers ?? ''
  return APPLIES_TO_CHOICES.find((choice) => choice.value === DISCOUNT_CODES.allTickets)?.label ?? ''
}

/** The validity window as the grid shows it (`20 Nov 2026 - 30 Nov 2026`); an open end is `-`. */
export const validityText = (discount: Discount): string =>
  discount.validFrom === null && discount.validTo === null ? '' : `${formatDate(discount.validFrom)} - ${formatDate(discount.validTo)}`

/** The quantity typed in the price preview as a whole number above 0; `undefined` when it is blank or not such a number. */
export const toPreviewQuantity = (text: string): number | undefined => toPositiveInt(text)

/** The query of the price preview from the chosen ticket and the quantity; `undefined` when the ticket is not chosen. */
export const toPreviewQuery = (eventId: number, ticketId: string | null, quantity: number): PricePreviewQuery | undefined => {
  const id = toPositiveInt(ticketId)
  return id === undefined ? undefined : { eventId, ticketId: id, quantity }
}

/** A new form: a percentage offer for all tickets, nothing typed. */
export const emptyDiscount = (): DiscountFormValues => ({
  ticketId: '',
  code: '',
  offerType: DISCOUNT_CODES.percentage,
  appliesTo: DISCOUNT_CODES.allTickets,
  ticketNumbers: '',
  validFrom: '',
  validTo: '',
})

/** Fills the edit form from the API discount. */
export const toFormValues = (discount: Discount): DiscountFormValues => ({
  ticketId: idToText(discount.ticketId),
  code: discount.code,
  offerType: idToText(discount.offerType),
  buyQuantity: discount.buyQuantity ?? undefined,
  getQuantity: discount.getQuantity ?? undefined,
  value: discount.value ?? undefined,
  appliesTo: idToText(discount.appliesTo) || DISCOUNT_CODES.allTickets,
  ticketNumbers: discount.ticketNumbers ?? '',
  validFrom: discount.validFrom ?? '',
  validTo: discount.validTo ?? '',
  usageLimit: discount.usageLimit ?? undefined,
})

/** The body of an add or an update: the fields of the chosen offer type only (the other ones are sent empty, the API stores them empty). */
export const toInput = (values: DiscountFormValues): DiscountInput => {
  const isBuyGet = values.offerType === DISCOUNT_CODES.buyGetFree
  const hasNumbers = !isBuyGet && (values.appliesTo === DISCOUNT_CODES.specificTickets || values.appliesTo === DISCOUNT_CODES.ticketRange)
  return {
    ticketId: toPositiveInt(values.ticketId) ?? 0,
    code: values.code.trim(),
    offerType: toPositiveInt(values.offerType) ?? 0,
    buyQuantity: isBuyGet ? (values.buyQuantity ?? null) : null,
    getQuantity: isBuyGet ? (values.getQuantity ?? null) : null,
    value: isBuyGet ? null : (values.value ?? null),
    appliesTo: isBuyGet ? null : (toPositiveInt(values.appliesTo) ?? null),
    ticketNumbers: hasNumbers ? (emptyToUndefined(values.ticketNumbers) ?? null) : null,
    validFrom: emptyToUndefined(values.validFrom) ?? null,
    validTo: emptyToUndefined(values.validTo) ?? null,
    usageLimit: values.usageLimit ?? null,
  }
}
