import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'

/** The column sizes and ranges of Event.Donation (`DonationLimits` of the Event API); the API validator is authoritative. */
export const DONATION_FIELD_LIMITS = Object.freeze({
  name: 100,
  amountMin: 0.01,
  amountMax: 99999999.99,
  amountStep: 0.01,
} as const)

/** The texts of the form rules: the same as the API validator (`DonationDTOValidator`). */
export const DONATION_MESSAGES = Object.freeze({
  nameRequired: 'Donor Name Is Required And Must Be At Most 100 Characters.',
  paymentTypeRequired: 'Payment Type Is Required.',
  amountRequired: 'Amount Is Required.',
  amountInvalid: 'Amount Must Be Between 0.01 And 99,999,999.99.',
  dateInvalid: 'Donation Date Is Required And Cannot Be In The Future.',
} as const)

const DATE_PATTERN = /^\d{4}-\d{2}-\d{2}$/
const CENTS_PER_UNIT = 100
const CENTS_TOLERANCE = 1e-6

/** True when `value` has at most two decimals. */
const hasCentsOnly = (value: number): boolean => Math.abs(value * CENTS_PER_UNIT - Math.round(value * CENTS_PER_UNIT)) < CENTS_TOLERANCE

/** True when `value` is an amount in 0.01 to 99,999,999.99 with at most two decimals; `undefined` (empty) is not. */
const isAmount = (value: number | undefined): boolean =>
  value !== undefined && Number.isFinite(value) && value >= DONATION_FIELD_LIMITS.amountMin && value <= DONATION_FIELD_LIMITS.amountMax && hasCentsOnly(value)

/** Form rules of the donation form, a preview of the API validator with the same texts; the API also checks the payment type and the date in the event's time zone. */
export const donationSchema = z.object({
  name: z.string().trim().min(1, DONATION_MESSAGES.nameRequired).max(DONATION_FIELD_LIMITS.name, DONATION_MESSAGES.nameRequired),
  paymentTypeId: z.string().min(1, DONATION_MESSAGES.paymentTypeRequired),
  amount: z.number().optional().superRefine((value, ctx) => {
    if (value === undefined) ctx.addIssue({ code: 'custom', message: DONATION_MESSAGES.amountRequired })
    else if (!isAmount(value)) ctx.addIssue({ code: 'custom', message: DONATION_MESSAGES.amountInvalid })
  }),
  donationDate: z.string().refine((value) => DATE_PATTERN.test(value) && !isFutureIsoDate(value), DONATION_MESSAGES.dateInvalid),
})
