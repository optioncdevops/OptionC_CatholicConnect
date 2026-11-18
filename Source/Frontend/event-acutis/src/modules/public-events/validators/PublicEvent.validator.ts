import { z } from 'zod'

/** The tickets per order of the API (`TicketLimits.PerOrderMin` and `PerOrderMax`, `PricePreviewQueryDTOValidator`); the API validator is authoritative. */
export const PUBLIC_EVENT_LIMITS = Object.freeze({
  perOrderMin: 1,
  perOrderMax: 100,
} as const)

/** The texts of the checkout rules (a preview of the API: the booking is validated again on the server). */
export const PUBLIC_EVENT_MESSAGES = Object.freeze({
  eventRequired: 'Event Is Required.',
  ticketRequired: 'Choose At Least One Ticket.',
  quantityInvalid: 'Quantity Must Be A Whole Number Of Tickets, Zero Or More.',
  quantityRemaining: 'Quantity Is More Than The Tickets Left.',
} as const)

/** The text of a quantity outside the tickets per order of a ticket. */
export const quantityRangeMessage = (ticketName: string, min: number, max: number): string =>
  `${ticketName}: Quantity Must Be Between ${String(min)} And ${String(max)}.`

/** The rules of the checkout: an event and at least one line of a ticket with a quantity within the API limits. */
export const checkoutSchema = z.object({
  eventId: z.number().int().positive(PUBLIC_EVENT_MESSAGES.eventRequired),
  lines: z
    .array(
      z.object({
        ticketId: z.number().int().positive(),
        quantity: z.number().int(PUBLIC_EVENT_MESSAGES.quantityInvalid).min(PUBLIC_EVENT_LIMITS.perOrderMin, PUBLIC_EVENT_MESSAGES.quantityInvalid).max(PUBLIC_EVENT_LIMITS.perOrderMax, PUBLIC_EVENT_MESSAGES.quantityInvalid),
      }),
    )
    .min(1, PUBLIC_EVENT_MESSAGES.ticketRequired),
})

/**
 * The problem of a quantity typed for one ticket, or `undefined` when it is fine. `0` (or nothing) means the ticket is not bought. A quantity
 * is within the ticket's tickets per order and not more than what is left (`remaining` is `null` when unlimited).
 */
export const validateQuantity = (quantity: number | undefined, ticket: { name: string; minPerOrder: number; maxPerOrder: number; remaining: number | null }): string | undefined => {
  if (quantity === undefined || quantity === 0) return undefined
  if (quantity < ticket.minPerOrder || quantity > ticket.maxPerOrder) return quantityRangeMessage(ticket.name, ticket.minPerOrder, ticket.maxPerOrder)
  if (ticket.remaining !== null && quantity > ticket.remaining) return PUBLIC_EVENT_MESSAGES.quantityRemaining
  return undefined
}
