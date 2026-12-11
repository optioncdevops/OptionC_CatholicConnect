import { z } from 'zod'

/** The tickets per order of the API (`TicketLimits.PerOrderMin` and `PerOrderMax`, `PricePreviewQueryDTOValidator`); the API validator is authoritative. */
export const PUBLIC_EVENT_LIMITS = Object.freeze({
  perOrderMin: 1,
  perOrderMax: 100,
} as const)

/** The texts of the quantity rules (a preview of the API: the server prices and validates every line). */
export const PUBLIC_EVENT_MESSAGES = Object.freeze({
  eventRequired: 'Event is required.',
  ticketRequired: 'Choose at least one ticket.',
  quantityInvalid: 'Quantity must be a whole number of tickets, zero or more.',
  quantityRemaining: 'Quantity is more than the tickets left.',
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

/** The limits of a pledge (`PledgeLimits` of the Event API; the API validator is authoritative). */
export const PLEDGE_FIELD_LIMITS = Object.freeze({
  name: 50,
  email: 255,
  message: 500,
  amountMin: 1,
  amountMax: 99999999.99,
  amountStep: 0.01,
} as const)

/** The texts of the pledge rules: the same as the API validator (`PledgeDTOValidator`). */
export const PLEDGE_MESSAGES = Object.freeze({
  firstNameInvalid: 'First name is required, at most 50 characters, letters only.',
  lastNameInvalid: 'Last name is required, at most 50 characters, letters only.',
  emailInvalid: 'Email must be a valid email address of at most 255 characters.',
  amountInvalid: 'Amount must be between 1.00 and 99,999,999.99.',
  messageInvalid: 'Message must be at most 500 characters and cannot contain < or >.',
} as const)

const PLEDGE_NAME_PATTERN = /^[\p{L}\p{M} '\-.]+$/u
const PLEDGE_EMAIL_PATTERN = /^[A-Za-z0-9._%+-]+@([A-Za-z0-9-]+\.)+[A-Za-z]{2,}$/
const PLEDGE_MESSAGE_PATTERN = /^[^<>]*$/
const CENTS_PER_UNIT = 100
const CENTS_TOLERANCE = 1e-6

/** Form rules of the pledge form, a preview of the API validator with the same texts. */
export const pledgeSchema = z.object({
  firstName: z.string().trim().min(1, PLEDGE_MESSAGES.firstNameInvalid).max(PLEDGE_FIELD_LIMITS.name, PLEDGE_MESSAGES.firstNameInvalid).regex(PLEDGE_NAME_PATTERN, PLEDGE_MESSAGES.firstNameInvalid),
  lastName: z.string().trim().min(1, PLEDGE_MESSAGES.lastNameInvalid).max(PLEDGE_FIELD_LIMITS.name, PLEDGE_MESSAGES.lastNameInvalid).regex(PLEDGE_NAME_PATTERN, PLEDGE_MESSAGES.lastNameInvalid),
  email: z.string().trim().min(1, PLEDGE_MESSAGES.emailInvalid).max(PLEDGE_FIELD_LIMITS.email, PLEDGE_MESSAGES.emailInvalid).regex(PLEDGE_EMAIL_PATTERN, PLEDGE_MESSAGES.emailInvalid),
  amount: z.number().optional().superRefine((value, ctx) => {
    const valid = value !== undefined && Number.isFinite(value) && value >= PLEDGE_FIELD_LIMITS.amountMin && value <= PLEDGE_FIELD_LIMITS.amountMax && Math.abs(value * CENTS_PER_UNIT - Math.round(value * CENTS_PER_UNIT)) < CENTS_TOLERANCE
    if (!valid) ctx.addIssue({ code: 'custom', message: PLEDGE_MESSAGES.amountInvalid })
  }),
  message: z.string().trim().max(PLEDGE_FIELD_LIMITS.message, PLEDGE_MESSAGES.messageInvalid).regex(PLEDGE_MESSAGE_PATTERN, PLEDGE_MESSAGES.messageInvalid),
})
