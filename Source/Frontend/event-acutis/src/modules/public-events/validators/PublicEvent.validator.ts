import { z } from 'zod'
import { toNumberOrUndefined } from '@app/utilities/valueConvert'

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

/** The limits of a pledge: the API's `PledgeLimits` and `PledgeDTOValidator` (names 50, e-mail 255, message 500, amount 1.00 to 99,999,999.99 with two decimals); the API validator is authoritative. */
export const PLEDGE_LIMITS = Object.freeze({
  nameMax: 50,
  emailMax: 255,
  messageMax: 500,
  amountMin: 1,
  amountMax: 99_999_999.99,
} as const)

/** The characters of a name (the API's `PledgeLimits.NamePattern`), of an e-mail address (`InvitationLimits.EmailPattern`) and of a message (no angle brackets). */
const NAME_PATTERN = /^[\p{L}\p{M} '\-.]+$/u
const EMAIL_PATTERN = /^[A-Za-z0-9._%+-]+@([A-Za-z0-9-]+\.)+[A-Za-z]{2,}$/
const MESSAGE_PATTERN = /^[^<>]*$/

/** The texts of the pledge form: the API's own texts. */
export const PLEDGE_MESSAGES = Object.freeze({
  firstNameRequired: 'First Name Is Required.',
  firstNameInvalid: 'First Name Can Only Hold Letters, Spaces, Apostrophes, Hyphens And Periods.',
  lastNameRequired: 'Last Name Is Required.',
  lastNameInvalid: 'Last Name Can Only Hold Letters, Spaces, Apostrophes, Hyphens And Periods.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email Address.',
  amountRequired: 'Amount Is Required.',
  amountRange: 'Amount Must Be Between 1.00 And 99,999,999.99.',
  amountDecimals: 'Amount Can Have At Most Two Decimals.',
  messageTooLong: 'Message Must Be At Most 500 Characters.',
  messageInvalid: 'Message Cannot Hold Angle Brackets.',
} as const)

/** True when a typed amount has at most two decimals. */
const hasTwoDecimalsAtMost = (value: number): boolean => Math.abs(value * 100 - Math.round(value * 100)) < 1e-6

/** The rules of the Donate Now form, a preview of the API validator with the same limits. A required field that is empty shows only its "Is Required" text. */
export const pledgeSchema = z.object({
  firstName: z.string().trim().min(1, PLEDGE_MESSAGES.firstNameRequired).max(PLEDGE_LIMITS.nameMax, PLEDGE_MESSAGES.firstNameInvalid).regex(NAME_PATTERN, PLEDGE_MESSAGES.firstNameInvalid),
  lastName: z.string().trim().min(1, PLEDGE_MESSAGES.lastNameRequired).max(PLEDGE_LIMITS.nameMax, PLEDGE_MESSAGES.lastNameInvalid).regex(NAME_PATTERN, PLEDGE_MESSAGES.lastNameInvalid),
  email: z.string().trim().min(1, PLEDGE_MESSAGES.emailRequired).max(PLEDGE_LIMITS.emailMax, PLEDGE_MESSAGES.emailInvalid).regex(EMAIL_PATTERN, PLEDGE_MESSAGES.emailInvalid),
  amount: z
    .string()
    .trim()
    .min(1, PLEDGE_MESSAGES.amountRequired)
    .superRefine((text, ctx) => {
      const value = toNumberOrUndefined(text)
      if (value === undefined || value < PLEDGE_LIMITS.amountMin || value > PLEDGE_LIMITS.amountMax) ctx.addIssue({ code: 'custom', message: PLEDGE_MESSAGES.amountRange })
      else if (!hasTwoDecimalsAtMost(value)) ctx.addIssue({ code: 'custom', message: PLEDGE_MESSAGES.amountDecimals })
    }),
  message: z.string().max(PLEDGE_LIMITS.messageMax, PLEDGE_MESSAGES.messageTooLong).regex(MESSAGE_PATTERN, PLEDGE_MESSAGES.messageInvalid),
})
