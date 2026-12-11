import { z } from 'zod'
import { STORE_SALES_FIELD_LIMITS, isAmountBetween, isWholeNumberBetween, looksLikeCardNumber } from './StoreSales.validator'

/** The limits of the payment procedures and validators (`StorePaymentLimits`, script 594); the API validators are authoritative. */
export const STORE_PAYMENT_FIELD_LIMITS = Object.freeze({
  holdMinutesMin: 5,
  holdMinutesMax: 240,
  holdDigits: 3,
  organizationIdMax: 2147483647,
  organizationIdDigits: 10,
  orgKey: 200,
  appKey: 64,
  refundReason: 250,
  gatewayReference: 100,
  refundAmountMax: STORE_SALES_FIELD_LIMITS.amountMax,
  refundAmountText: STORE_SALES_FIELD_LIMITS.amountText,
} as const)

/** How an order is paid (`StoreOrder.PaymentMode`): at hand-over (cash or check at pickup or on delivery) or online by card. */
export const STORE_PAYMENT_MODE = Object.freeze({ handover: 1, online: 2 } as const)

/** The payment status of an order (`StoreOrder.PaymentStatus`). */
export const STORE_ORDER_PAYMENT_STATUS = Object.freeze({ notApplicable: 0, awaiting: 1, paid: 2, partiallyRefunded: 3, refunded: 4 } as const)

/** The status of one payment attempt (`StorePaymentAttempt.Status`). */
export const STORE_ATTEMPT_STATUS = Object.freeze({ created: 1, redirected: 2, processing: 3, paid: 4, failed: 5, cancelled: 6, expired: 7, reversed: 8, disputed: 9 } as const)

/** The status of a refund (`StorePaymentRefund.Status`). */
export const STORE_REFUND_STATUS = Object.freeze({ requested: 1, sent: 2, done: 3, failed: 4, manualPending: 5 } as const)

/** The sort keys of the payment queue (the keys the API whitelists). */
export const STORE_PAYMENT_SORT = Object.freeze({ date: 'date', amount: 'amount', status: 'status' } as const)

/** The texts of the form rules (the same as the API validators). */
export const STORE_PAYMENT_MESSAGES = Object.freeze({
  holdRequired: 'Payment Hold Minutes Is Required.',
  holdInvalid: 'Payment Hold Minutes Must Be A Whole Number From 5 To 240.',
  organizationRequired: 'MattMoney Organization Id Is Required.',
  organizationInvalid: 'Merchant Organization Id Must Be A Whole Number Above 0.',
  orgKeyTooLong: 'Organization Key Must Be 200 Characters Or Fewer.',
  appKeyTooLong: 'Application Key Must Be 64 Characters Or Fewer.',
  /** The hint under a key when one is saved (the key itself is never shown). */
  keySaved: 'A key is saved. Leave empty to keep it.',
  keyMissing: 'No key is saved yet.',
  /** The placeholder of a key field when a key is saved: dots only (the key itself never reaches the page). */
  keyMask: '••••••••••••••••',
  refundAmountInvalid: 'Refund Amount Must Be An Amount Above 0 With Two Decimals At Most.',
  refundReasonRequired: 'Reason Is Required.',
  refundReasonTooLong: 'Reason Must Be 250 Characters Or Fewer.',
  refundReferenceRequired: 'Refund Reference Is Required.',
  refundReferenceTooLong: 'Refund Reference Must Be 100 Characters Or Fewer.',
  refundReferenceCardNumber: 'Refund Reference Must Not Be A Card Number.',
  dateRangeInvalid: 'The End Date Must Not Be Before The Start Date.',
} as const)

/** The schema of the Payment Settings form: the hold time is a whole number of minutes from 5 to 240. */
export const storePaymentSettingSchema = z.object({
  onlinePaymentEnabled: z.boolean(),
  allowPayAtPickup: z.boolean(),
  paymentHoldMinutes: z.string().trim().min(1, STORE_PAYMENT_MESSAGES.holdRequired).refine((text) => isWholeNumberBetween(text, STORE_PAYMENT_FIELD_LIMITS.holdMinutesMin, STORE_PAYMENT_FIELD_LIMITS.holdMinutesMax), STORE_PAYMENT_MESSAGES.holdInvalid),
})

/** The schema of the MattMoney form (a copy of Donor's): the organization id is a whole number above 0; the keys are optional (blank keeps the saved one), at most 200 and 64 characters. */
export const storePaymentAccountSchema = z.object({
  providerOrganizationId: z.string().trim().min(1, STORE_PAYMENT_MESSAGES.organizationRequired).refine((text) => isWholeNumberBetween(text, 1, STORE_PAYMENT_FIELD_LIMITS.organizationIdMax), STORE_PAYMENT_MESSAGES.organizationInvalid),
  orgKey: z.string().max(STORE_PAYMENT_FIELD_LIMITS.orgKey, STORE_PAYMENT_MESSAGES.orgKeyTooLong),
  appKey: z.string().max(STORE_PAYMENT_FIELD_LIMITS.appKey, STORE_PAYMENT_MESSAGES.appKeyTooLong),
  isCardEnabled: z.boolean(),
  isAchEnabled: z.boolean(),
})

/** The schema of the Request Refund form: an empty amount refunds what is left; the reason is required. */
export const storePaymentRefundSchema = z.object({
  amount: z.string().trim().refine((text) => text === '' || isAmountBetween(text, 0.01, STORE_PAYMENT_FIELD_LIMITS.refundAmountMax), STORE_PAYMENT_MESSAGES.refundAmountInvalid),
  reason: z.string().trim().min(1, STORE_PAYMENT_MESSAGES.refundReasonRequired).max(STORE_PAYMENT_FIELD_LIMITS.refundReason, STORE_PAYMENT_MESSAGES.refundReasonTooLong),
})

/** The schema of the Mark Refund Done form: the reference of the provider's admin is required and is never a card number. */
export const storePaymentRefundDoneSchema = z.object({
  gatewayRefundReference: z.string().trim()
    .min(1, STORE_PAYMENT_MESSAGES.refundReferenceRequired)
    .max(STORE_PAYMENT_FIELD_LIMITS.gatewayReference, STORE_PAYMENT_MESSAGES.refundReferenceTooLong)
    .refine((text) => !looksLikeCardNumber(text), STORE_PAYMENT_MESSAGES.refundReferenceCardNumber),
})

/** The message of a date range whose end is before its start (days as `yyyy-MM-dd`), or `undefined` when the range is fine or open. */
export const paymentDateRangeError = (dateFrom: string, dateTo: string): string | undefined =>
  dateFrom !== '' && dateTo !== '' && dateTo < dateFrom ? STORE_PAYMENT_MESSAGES.dateRangeInvalid : undefined
