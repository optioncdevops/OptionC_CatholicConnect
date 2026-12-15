import { z } from 'zod'
import { isWholeNumberBetween } from './StoreSales.validator'

/** The column sizes of the Phase C tables (script 583) and the limits of the order procedures; the API validators are authoritative. */
export const STORE_ORDER_FIELD_LIMITS = Object.freeze({
  orderNotes: 500,
  giftRecipientName: 100,
  giftRecipientEmail: 254,
  giftMessage: 300,
  completeNotes: 250,
  orderReason: 250,
  pickupInstructions: 500,
  deliveryNote: 500,
  quantityMax: 99999,
  quantityDigits: 5,
  hoursMax: 720,
  hoursDigits: 3,
  openOrdersMax: 50,
  openOrdersDigits: 2,
  orderLinesMax: 100,
  orderLinesDigits: 3,
  paymentsMax: 4,
} as const)

/** The statuses of an order (`StoreLimits.OrderStatus*`). */
export const STORE_ORDER_STATUS = Object.freeze({ new: 1, confirmed: 2, packed: 3, ready: 4, completed: 5, cancelled: 6, shipped: 7, outForDelivery: 8, delivered: 9, deliveryFailed: 10, returned: 11, awaitingPayment: 12 } as const)

/** How an order is handed over (`StoreOrder.FulfilmentType`): collected at the parish or delivered. */
export const STORE_FULFILMENT = Object.freeze({ pickup: 1, delivery: 2 } as const)

/** Who cancelled an order (`Parish.StoreOrder.CancelSource`): the member, the office, or the expiry job. */
export const STORE_ORDER_CANCEL_SOURCE = Object.freeze({ member: 1, office: 2, expired: 3 } as const)

/** What is wrong with a cart line (`GetCart`, `problem`). */
export const STORE_CART_PROBLEM = Object.freeze({ none: 0, notOrderable: 1, notEnough: 2 } as const)

/** The sort keys of the order lists (the keys the API whitelists). */
export const STORE_ORDER_SORT = Object.freeze({
  queue: { date: 'date', number: 'number', total: 'total', expires: 'expires' },
  mine: { date: 'date', number: 'number', total: 'total' },
  receipts: { date: 'date', receipt: 'receipt', total: 'total' },
  returns: { date: 'date', number: 'number', amount: 'amount' },
} as const)

/** The texts of the form rules (the same as the API validators). */
export const STORE_ORDER_MESSAGES = Object.freeze({
  quantityRequired: 'Quantity Is Required.',
  quantityInvalid: 'Quantity Must Be A Whole Number From 1 To 99999.',
  notesTooLong: 'Notes Must Be 500 Characters Or Fewer.',
  giftRecipientNameRequired: 'Gift Recipient Name Is Required.',
  giftRecipientNameTooLong: 'Gift Recipient Name Must Be 100 Characters Or Fewer.',
  giftRecipientPhoneRequired: 'Gift Recipient Phone Is Required.',
  giftRecipientPhoneInvalid: 'Enter A Phone Number As (999) 999-9999.',
  giftRecipientEmailRequired: 'Gift Recipient Email Is Required.',
  giftRecipientEmailInvalid: 'Enter A Valid Gift Recipient Email.',
  giftMessageTooLong: 'Gift Message Must Be 300 Characters Or Fewer.',
  completeNotesTooLong: 'Notes Must Be 250 Characters Or Fewer.',
  reasonRequired: 'Reason Is Required.',
  reasonTooLong: 'Reason Must Be 250 Characters Or Fewer.',
  hoursRequired: 'Hours Is Required.',
  hoursInvalid: 'Hours Must Be A Whole Number From 1 To 720.',
  reservationHoursRequired: 'Reservation Hours Is Required.',
  reservationHoursInvalid: 'Reservation Hours Must Be A Whole Number From 1 To 720.',
  maxOpenOrdersRequired: 'Open Orders Per Member Is Required.',
  maxOpenOrdersInvalid: 'Open Orders Per Member Must Be A Whole Number From 1 To 50.',
  maxLinesRequired: 'Items Per Order Is Required.',
  maxLinesInvalid: 'Items Per Order Must Be A Whole Number From 1 To 100.',
  deliveryNoteTooLong: 'Delivery Note Must Be 500 Characters Or Fewer.',
  pickupInstructionsTooLong: 'Pickup Instructions Must Be 500 Characters Or Fewer.',
  paymentRequired: 'Add At Least One Payment.',
  paymentMethodRequired: 'Payment Method Is Required.',
  paymentMethodRepeated: 'Each Payment Method Can Be Used Only Once.',
  paymentAmountRequired: 'Payment Amount Is Required.',
  paymentAmountInvalid: 'Payment Amount Must Be An Amount Above 0 With Two Decimals At Most.',
  paymentReferenceTooLong: 'Reference Must Be 50 Characters Or Fewer.',
  paymentReferenceCardNumber: 'Reference Must Not Be A Card Number.',
  paymentShort: 'The Payments Do Not Cover The Total.',
  changeNeedsCash: 'Change Can Only Be Given Against A Cash Payment.',
} as const)

/** The schema of the quantity box of a cart line: a whole number from 1 to 99999 (removing a line has its own button). */
export const storeCartQuantitySchema = z.object({
  quantity: z.string().trim().min(1, STORE_ORDER_MESSAGES.quantityRequired).refine((text) => isWholeNumberBetween(text, 1, STORE_ORDER_FIELD_LIMITS.quantityMax), STORE_ORDER_MESSAGES.quantityInvalid),
})

/** The schema of the Cancel Order form of the office: the reason is required. */
export const storeOrderCancelSchema = z.object({
  reason: z.string().trim().min(1, STORE_ORDER_MESSAGES.reasonRequired).max(STORE_ORDER_FIELD_LIMITS.orderReason, STORE_ORDER_MESSAGES.reasonTooLong),
})

/** The schema of the Extend Hold form: the hours to add are a whole number from 1 to 720. */
export const storeOrderExtendSchema = z.object({
  hours: z.string().trim().min(1, STORE_ORDER_MESSAGES.hoursRequired).refine((text) => isWholeNumberBetween(text, 1, STORE_ORDER_FIELD_LIMITS.hoursMax), STORE_ORDER_MESSAGES.hoursInvalid),
})

/** The schema of the Cancel Order form of the member: the reason is optional. */
export const storeMyOrderCancelSchema = z.object({
  reason: z.string().trim().max(STORE_ORDER_FIELD_LIMITS.orderReason, STORE_ORDER_MESSAGES.reasonTooLong),
})

/** The schema of the Order Settings form. */
export const storeOrderSettingSchema = z.object({
  orderingEnabled: z.boolean(),
  reservationHours: z.string().trim().min(1, STORE_ORDER_MESSAGES.reservationHoursRequired).refine((text) => isWholeNumberBetween(text, 1, STORE_ORDER_FIELD_LIMITS.hoursMax), STORE_ORDER_MESSAGES.reservationHoursInvalid),
  maxOpenOrdersPerMember: z.string().trim().min(1, STORE_ORDER_MESSAGES.maxOpenOrdersRequired).refine((text) => isWholeNumberBetween(text, 1, STORE_ORDER_FIELD_LIMITS.openOrdersMax), STORE_ORDER_MESSAGES.maxOpenOrdersInvalid),
  maxLinesPerOrder: z.string().trim().min(1, STORE_ORDER_MESSAGES.maxLinesRequired).refine((text) => isWholeNumberBetween(text, 1, STORE_ORDER_FIELD_LIMITS.orderLinesMax), STORE_ORDER_MESSAGES.maxLinesInvalid),
  pickupInstructions: z.string().trim().max(STORE_ORDER_FIELD_LIMITS.pickupInstructions, STORE_ORDER_MESSAGES.pickupInstructionsTooLong),
  deliveryEnabled: z.boolean(),
  allowCashOnDelivery: z.boolean(),
  deliveryNote: z.string().trim().max(STORE_ORDER_FIELD_LIMITS.deliveryNote, STORE_ORDER_MESSAGES.deliveryNoteTooLong),
})

/** The schema of the Complete Order form for an order paid online: a note only and no payment (the API takes none for an order paid by card). */
export const storeOrderPaidSchema = (notesRule: { max: number; message: string } = { max: STORE_ORDER_FIELD_LIMITS.completeNotes, message: STORE_ORDER_MESSAGES.completeNotesTooLong }) =>
  z.object({
    notes: z.string().trim().max(notesRule.max, notesRule.message),
    payments: z.array(z.object({ method: z.string(), amount: z.string().trim(), reference: z.string().trim() })).max(0),
  })
