import { z } from 'zod'

/** The column sizes and ranges of Event.Ticket (`TicketLimits` of the Event API); the API validator is authoritative. */
export const TICKET_FIELD_LIMITS = Object.freeze({
  nameMax: 50,
  description: 500,
  priceMin: 0,
  priceMax: 999999.99,
  priceStep: 0.01,
  quantityMin: 0,
  quantityMax: 99999,
  quantityStep: 1,
  perOrderMin: 1,
  perOrderMax: 100,
  perOrderDefaultMax: 10,
  perOrderStep: 1,
} as const)

/** The Free / Paid choice of the form (the radio group holds text): `1` paid, `0` free. */
export const TICKET_PRICING = Object.freeze({ free: '0', paid: '1' } as const)

/** The texts of the form rules: the same as the API validator (`TicketDTOValidator`) and its result codes. */
export const TICKET_MESSAGES = Object.freeze({
  ticketNameRequired: 'Ticket name is required.',
  ticketNameTooLong: 'Ticket name must be at most 50 characters.',
  priceRequired: 'Ticket price is required.',
  priceRange: 'Ticket price must be greater than 0 and at most 999,999.99.',
  quantityRequired: 'Available quantity is required.',
  quantityRange: 'Available quantity must be between 0 and 99,999.',
  descriptionTooLong: 'Ticket description must be at most 500 characters.',
  startDateRequired: 'Sales start date is required.',
  startTimeRequired: 'Sales start time is required.',
  endDateRequired: 'Sales end date is required.',
  endTimeRequired: 'Sales end time is required.',
  startDateInvalid: 'Sales start date is not a valid date.',
  startTimeInvalid: 'Sales start time is not a valid time.',
  endDateInvalid: 'Sales end date is not a valid date.',
  endTimeInvalid: 'Sales end time is not a valid time.',
  periodOrder: 'The sales period must end after it starts.',
  minPerOrderRequired: 'Minimum tickets per order is required.',
  maxPerOrderRequired: 'Maximum tickets per order is required.',
  perOrderRange: 'Tickets per order must be between 1 and 100.',
  minAboveMax: 'Minimum tickets per order cannot be more than the maximum.',
  maxAboveQuantity: 'Maximum tickets per order cannot be more than the available quantity.',
  quantityAboveParticipants: 'Ticket quantity cannot be more than the number of participants of the event.',
  quantityAbovePlacesLeft: (placesLeft: number): string => `The other tickets already use the places of the event: only ${String(placesLeft)} left for this ticket.`,
  salesEndAfterEvent: 'The sales period must end no later than the end of the event.',
} as const)

const DATE_PATTERN = /^\d{4}-\d{2}-\d{2}$/
const TIME_PATTERN = /^\d{2}:\d{2}(:\d{2})?$/
const TIME_LENGTH = 5

/** A number held as `number | undefined` while the field is empty: required, then a whole number in a range, else the message. */
const wholeNumber = (min: number, max: number, required: string, message: string) =>
  z.number().optional().superRefine((value, ctx) => {
    if (value === undefined) ctx.addIssue({ code: 'custom', message: required })
    else if (!Number.isInteger(value) || value < min || value > max) ctx.addIssue({ code: 'custom', message })
  })

/** The start or the end of the sales as one comparable text (`2026-11-20T09:30`); the two parts are already checked. */
const momentOf = (date: string, time: string): string => `${date}T${time.slice(0, TIME_LENGTH)}`

/**
 * Form rules of the ticket form, a preview of the API validator with the same texts: the ticket type, the price of a paid ticket, the quantity,
 * the description, the sales dates and times, and the tickets per order. The API also refuses a type already used by the event, a sales end that
 * is in the past or after the end of the event, a quantity above the participants of the event and more than 50 tickets.
 */
export const ticketSchema = z
  .object({
    ticketName: z.string().trim().min(1, TICKET_MESSAGES.ticketNameRequired).max(TICKET_FIELD_LIMITS.nameMax, TICKET_MESSAGES.ticketNameTooLong),
    isPaid: z.string(),
    price: z.number().optional(),
    quantity: wholeNumber(TICKET_FIELD_LIMITS.quantityMin, TICKET_FIELD_LIMITS.quantityMax, TICKET_MESSAGES.quantityRequired, TICKET_MESSAGES.quantityRange),
    description: z.string().trim().max(TICKET_FIELD_LIMITS.description, TICKET_MESSAGES.descriptionTooLong),
    salesStartDate: z.string().min(1, TICKET_MESSAGES.startDateRequired).regex(DATE_PATTERN, TICKET_MESSAGES.startDateInvalid),
    salesStartTime: z.string().min(1, TICKET_MESSAGES.startTimeRequired).regex(TIME_PATTERN, TICKET_MESSAGES.startTimeInvalid),
    salesEndDate: z.string().min(1, TICKET_MESSAGES.endDateRequired).regex(DATE_PATTERN, TICKET_MESSAGES.endDateInvalid),
    salesEndTime: z.string().min(1, TICKET_MESSAGES.endTimeRequired).regex(TIME_PATTERN, TICKET_MESSAGES.endTimeInvalid),
    minPerOrder: wholeNumber(TICKET_FIELD_LIMITS.perOrderMin, TICKET_FIELD_LIMITS.perOrderMax, TICKET_MESSAGES.minPerOrderRequired, TICKET_MESSAGES.perOrderRange),
    maxPerOrder: wholeNumber(TICKET_FIELD_LIMITS.perOrderMin, TICKET_FIELD_LIMITS.perOrderMax, TICKET_MESSAGES.maxPerOrderRequired, TICKET_MESSAGES.perOrderRange),
  })
  .superRefine((v, ctx) => {
    if (v.isPaid === TICKET_PRICING.paid) {
      if (v.price === undefined) ctx.addIssue({ code: 'custom', path: ['price'], message: TICKET_MESSAGES.priceRequired })
      else if (v.price <= TICKET_FIELD_LIMITS.priceMin || v.price > TICKET_FIELD_LIMITS.priceMax) ctx.addIssue({ code: 'custom', path: ['price'], message: TICKET_MESSAGES.priceRange })
    }
    const hasPeriod = DATE_PATTERN.test(v.salesStartDate) && TIME_PATTERN.test(v.salesStartTime) && DATE_PATTERN.test(v.salesEndDate) && TIME_PATTERN.test(v.salesEndTime)
    if (hasPeriod && momentOf(v.salesEndDate, v.salesEndTime) <= momentOf(v.salesStartDate, v.salesStartTime)) {
      ctx.addIssue({ code: 'custom', path: ['salesEndDate'], message: TICKET_MESSAGES.periodOrder })
    }
    const { minPerOrder: min, maxPerOrder: max, quantity } = v
    if (min !== undefined && max !== undefined && min > max) ctx.addIssue({ code: 'custom', path: ['minPerOrder'], message: TICKET_MESSAGES.minAboveMax })
    if (max !== undefined && quantity !== undefined && quantity > 0 && max > quantity) ctx.addIssue({ code: 'custom', path: ['maxPerOrder'], message: TICKET_MESSAGES.maxAboveQuantity })
  })

/** What the event gives the ticket rules: its participant limit and the end of the event in its own time zone (`yyyy-MM-dd` and `HH:mm`). */
export interface TicketEventLimits {
  numberOfParticipants: number
  eventEndDate: string
  eventEndTime: string
}

/**
 * The warnings of the inline preview: the quantity is above the participants of the event, or the sales end after the event ends. They are only a
 * hint shown while the person types; the API refuses the save with its own message and stays authoritative.
 */
export const ticketWarnings = (values: { quantity?: number | undefined; salesEndDate: string; salesEndTime: string }, event: TicketEventLimits, placesLeft: number): string[] => {
  const warnings: string[] = []
  if (values.quantity !== undefined && values.quantity > event.numberOfParticipants) warnings.push(TICKET_MESSAGES.quantityAboveParticipants)
  else if (values.quantity !== undefined && values.quantity > placesLeft) warnings.push(TICKET_MESSAGES.quantityAbovePlacesLeft(placesLeft))
  if (DATE_PATTERN.test(values.salesEndDate) && TIME_PATTERN.test(values.salesEndTime) && momentOf(values.salesEndDate, values.salesEndTime) > momentOf(event.eventEndDate, event.eventEndTime)) {
    warnings.push(TICKET_MESSAGES.salesEndAfterEvent)
  }
  return warnings
}
