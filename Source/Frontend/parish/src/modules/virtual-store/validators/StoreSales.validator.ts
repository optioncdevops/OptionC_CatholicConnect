import { z } from 'zod'
import { toNumberOrUndefined } from '@app/utilities/valueConvert'
import type { StoreSaleFormValues, StoreSaleTotals } from '../types/StoreSales.types'

/** The column sizes of the Phase B tables (script 580) and the limits of the sales procedure; the API validators are authoritative. */
export const STORE_SALES_FIELD_LIMITS = Object.freeze({
  customerName: 150,
  saleNotes: 500,
  paymentReference: 50,
  returnReason: 250,
  returnNotes: 500,
  receiptPrefix: 10,
  receiptFooter: 250,
  maxLines: 100,
  quantityMax: 99999,
  quantityDigits: 5,
  amountMax: 999999999.99,
  percentMax: 100,
  returnPeriodMax: 3650,
  returnPeriodDigits: 4,
  idempotencyKeyMax: 64,
  receiptNumber: 30,
  amountText: 12,
  percentText: 6,
} as const)

/** The payment and refund methods (`StoreLimits.Payment*`). */
export const STORE_PAYMENT_METHOD = Object.freeze({ cash: 1, card: 2, check: 3, other: 4 } as const)

/** The kinds of discount of a sale (`StoreLimits.Discount*`). */
export const STORE_DISCOUNT_TYPE = Object.freeze({ percent: 1, amount: 2 } as const)

/** The statuses of a sale (`StoreLimits.Sale*`): completed, partly returned, fully returned. */
export const STORE_SALE_STATUS = Object.freeze({ completed: 1, partiallyReturned: 2, fullyReturned: 3 } as const)

/** The sort keys of the sales lists (the keys the API whitelists). */
export const STORE_SALES_SORT = Object.freeze({
  sales: { date: 'date', receipt: 'receipt', total: 'total', customer: 'customer' },
  returns: { date: 'date', number: 'number', amount: 'amount' },
  daily: { date: 'date', total: 'total' },
  items: { name: 'name', code: 'code', quantity: 'quantity', amount: 'amount' },
} as const)

/** The texts of the form rules (the same as the API validators). */
export const STORE_SALES_MESSAGES = Object.freeze({
  linesRequired: 'Add At Least One Item To The Sale.',
  linesTooMany: 'A Sale Can Have At Most 100 Items.',
  quantityRequired: 'Quantity Is Required.',
  quantityInvalid: 'Quantity Must Be A Whole Number From 1 To 99999.',
  quantityOverStock: 'Quantity Is More Than The Stock Available.',
  customerNameTooLong: 'Customer Name Must Be 150 Characters Or Fewer.',
  notesTooLong: 'Notes Must Be 500 Characters Or Fewer.',
  discountValueRequired: 'Discount Value Is Required.',
  discountValueInvalid: 'Discount Value Must Be An Amount With Two Decimals At Most.',
  discountPercentRange: 'A Percent Discount Must Be From 0 To 100.',
  discountAmountRange: 'A Discount Cannot Be More Than The Subtotal.',
  discountOverLimit: 'This Discount Is More Than Your Role May Give.',
  paymentRequired: 'Add At Least One Payment.',
  paymentMethodRequired: 'Payment Method Is Required.',
  paymentAmountRequired: 'Payment Amount Is Required.',
  paymentAmountInvalid: 'Payment Amount Must Be An Amount Above 0 With Two Decimals At Most.',
  paymentReferenceTooLong: 'Reference Must Be 50 Characters Or Fewer.',
  paymentReferenceCardNumber: 'Reference Must Not Be A Card Number.',
  paymentShort: 'The Payments Do Not Cover The Total.',
  changeNeedsCash: 'Change Can Only Be Given Against A Cash Payment.',
  returnLinesRequired: 'Choose At Least One Item To Return.',
  returnQuantityInvalid: 'Return Quantity Must Be A Whole Number From 0 To The Quantity That Can Be Returned.',
  returnReasonRequired: 'Reason Is Required.',
  returnReasonTooLong: 'Reason Must Be 250 Characters Or Fewer.',
  returnNotesTooLong: 'Notes Must Be 500 Characters Or Fewer.',
  refundMethodRequired: 'Refund Method Is Required.',
  receiptNumberRequired: 'Receipt Number Is Required.',
  receiptNumberTooLong: 'Receipt Number Must Be 30 Characters Or Fewer.',
  taxRateRequired: 'Tax Rate Is Required.',
  taxRateInvalid: 'Tax Rate Must Be From 0 To 100 With Two Decimals At Most.',
  receiptPrefixRequired: 'Receipt Prefix Is Required.',
  receiptPrefixTooLong: 'Receipt Prefix Must Be 10 Characters Or Fewer.',
  receiptFooterTooLong: 'Receipt Footer Must Be 250 Characters Or Fewer.',
  returnPeriodInvalid: 'Return Period Must Be A Whole Number From 0 To 3650.',
  staffDiscountRequired: 'Staff Maximum Discount Is Required.',
  staffDiscountInvalid: 'Staff Maximum Discount Must Be From 0 To 100 With Two Decimals At Most.',
} as const)

/** A whole number written with digits only. */
const WHOLE_NUMBER = /^\d+$/
/** An amount with at most two decimals. */
export const AMOUNT = /^\d+(\.\d{1,2})?$/
/** A payment reference with 12 or more digits anywhere, which a card number has (the API refuses the same, script 586). */
export const looksLikeCardNumber = (text: string): boolean => text.replace(/\D/g, '').length >= 12
/** The number of cents a text holds, or NaN when it holds none. */
export const centsOf = (text: string): number => Math.round((toNumberOrUndefined(text) ?? Number.NaN) * 100)
/** The number a text holds, or NaN when it holds none. */
export const numberOf = (text: string): number => toNumberOrUndefined(text) ?? Number.NaN
/** True when `text` is a whole number from `min` to `max`. */
export const isWholeNumberBetween = (text: string, min: number, max: number): boolean => WHOLE_NUMBER.test(text) && numberOf(text) >= min && numberOf(text) <= max
/** True when `text` is an amount with at most two decimals from `min` to `max`. */
export const isAmountBetween = (text: string, min: number, max: number): boolean => AMOUNT.test(text) && numberOf(text) >= min && numberOf(text) <= max

/** What the sale schema needs to know from the screen: the discount limit of the role and the figures worked out from the form (the server works out the real ones). */
export interface StoreSaleRules {
  canDiscountAny: boolean
  maxDiscountPercent: number
  totals: (values: StoreSaleFormValues) => StoreSaleTotals
}

/**
 * The schema of the New Sale form: at least one line (each a whole quantity within the stock), a valid discount within the limit of the role, at least one payment (a method and an
 * amount above 0, a reference that is not a card number) and payments that cover the total (change only against cash). A preview: the server checks the same rules and the rest.
 */
export const storeSaleSchema = (rules: StoreSaleRules) =>
  z
    .object({
      memberId: z.string(),
      customerName: z.string().trim().max(STORE_SALES_FIELD_LIMITS.customerName, STORE_SALES_MESSAGES.customerNameTooLong),
      discountType: z.string(),
      discountValue: z.string().trim(),
      notes: z.string().trim().max(STORE_SALES_FIELD_LIMITS.saleNotes, STORE_SALES_MESSAGES.notesTooLong),
      lines: z
        .array(z.object({ itemId: z.number(), name: z.string(), code: z.string(), price: z.number(), available: z.number(), quantity: z.string().trim() }))
        .min(1, STORE_SALES_MESSAGES.linesRequired)
        .max(STORE_SALES_FIELD_LIMITS.maxLines, STORE_SALES_MESSAGES.linesTooMany),
      payments: z.array(z.object({ method: z.string(), amount: z.string().trim(), reference: z.string().trim() })).min(1, STORE_SALES_MESSAGES.paymentRequired),
    })
    .superRefine((v, ctx) => {
      v.lines.forEach((line, index) => {
        if (line.quantity === '') ctx.addIssue({ code: 'custom', path: ['lines', index, 'quantity'], message: STORE_SALES_MESSAGES.quantityRequired })
        else if (!isWholeNumberBetween(line.quantity, 1, STORE_SALES_FIELD_LIMITS.quantityMax)) ctx.addIssue({ code: 'custom', path: ['lines', index, 'quantity'], message: STORE_SALES_MESSAGES.quantityInvalid })
        else if (numberOf(line.quantity) > line.available) ctx.addIssue({ code: 'custom', path: ['lines', index, 'quantity'], message: STORE_SALES_MESSAGES.quantityOverStock })
      })

      const totals = rules.totals(v)
      if (v.discountType !== '') {
        if (v.discountValue === '') ctx.addIssue({ code: 'custom', path: ['discountValue'], message: STORE_SALES_MESSAGES.discountValueRequired })
        else if (!AMOUNT.test(v.discountValue)) ctx.addIssue({ code: 'custom', path: ['discountValue'], message: STORE_SALES_MESSAGES.discountValueInvalid })
        else if (v.discountType === String(STORE_DISCOUNT_TYPE.percent) && !isAmountBetween(v.discountValue, 0, STORE_SALES_FIELD_LIMITS.percentMax)) ctx.addIssue({ code: 'custom', path: ['discountValue'], message: STORE_SALES_MESSAGES.discountPercentRange })
        else if (v.discountType === String(STORE_DISCOUNT_TYPE.amount) && centsOf(v.discountValue) > Math.round(totals.subtotal * 100)) ctx.addIssue({ code: 'custom', path: ['discountValue'], message: STORE_SALES_MESSAGES.discountAmountRange })
        else if (!rules.canDiscountAny && Math.round(totals.discount * 100) > Math.round(totals.subtotal * rules.maxDiscountPercent)) ctx.addIssue({ code: 'custom', path: ['discountValue'], message: STORE_SALES_MESSAGES.discountOverLimit })
      }

      let paidCents = 0
      let cashCents = 0
      v.payments.forEach((payment, index) => {
        if (payment.method === '') ctx.addIssue({ code: 'custom', path: ['payments', index, 'method'], message: STORE_SALES_MESSAGES.paymentMethodRequired })
        if (payment.amount === '') ctx.addIssue({ code: 'custom', path: ['payments', index, 'amount'], message: STORE_SALES_MESSAGES.paymentAmountRequired })
        else if (!isAmountBetween(payment.amount, 0.01, STORE_SALES_FIELD_LIMITS.amountMax)) ctx.addIssue({ code: 'custom', path: ['payments', index, 'amount'], message: STORE_SALES_MESSAGES.paymentAmountInvalid })
        else {
          paidCents += centsOf(payment.amount)
          if (payment.method === String(STORE_PAYMENT_METHOD.cash)) cashCents += centsOf(payment.amount)
        }
        if (payment.reference.length > STORE_SALES_FIELD_LIMITS.paymentReference) ctx.addIssue({ code: 'custom', path: ['payments', index, 'reference'], message: STORE_SALES_MESSAGES.paymentReferenceTooLong })
        else if (looksLikeCardNumber(payment.reference)) ctx.addIssue({ code: 'custom', path: ['payments', index, 'reference'], message: STORE_SALES_MESSAGES.paymentReferenceCardNumber })
      })

      const totalCents = Math.round(totals.total * 100)
      if (v.payments.length > 0 && paidCents < totalCents) ctx.addIssue({ code: 'custom', path: ['payments'], message: STORE_SALES_MESSAGES.paymentShort })
      else if (paidCents > totalCents && cashCents < paidCents - totalCents) ctx.addIssue({ code: 'custom', path: ['payments'], message: STORE_SALES_MESSAGES.changeNeedsCash })
    })

/** The schema of the New Return form: a return quantity within what can still be returned on at least one line, the required reason and refund method. */
export const storeReturnSchema = z
  .object({
    reason: z.string().trim().min(1, STORE_SALES_MESSAGES.returnReasonRequired).max(STORE_SALES_FIELD_LIMITS.returnReason, STORE_SALES_MESSAGES.returnReasonTooLong),
    refundMethod: z.string().min(1, STORE_SALES_MESSAGES.refundMethodRequired),
    notes: z.string().trim().max(STORE_SALES_FIELD_LIMITS.returnNotes, STORE_SALES_MESSAGES.returnNotesTooLong),
    lines: z.array(z.object({ saleLineId: z.number(), name: z.string(), returnable: z.number(), quantity: z.string().trim(), restock: z.boolean() })),
  })
  .superRefine((v, ctx) => {
    let chosen = 0
    v.lines.forEach((line, index) => {
      if (line.quantity === '' || line.quantity === '0') return
      if (!isWholeNumberBetween(line.quantity, 0, line.returnable)) ctx.addIssue({ code: 'custom', path: ['lines', index, 'quantity'], message: STORE_SALES_MESSAGES.returnQuantityInvalid })
      else chosen += 1
    })
    if (chosen === 0) ctx.addIssue({ code: 'custom', path: ['lines'], message: STORE_SALES_MESSAGES.returnLinesRequired })
  })

/** The schema of the receipt number box of the New Return tab. */
export const storeReceiptLookupSchema = z.object({
  receiptNumber: z.string().trim().min(1, STORE_SALES_MESSAGES.receiptNumberRequired).max(STORE_SALES_FIELD_LIMITS.receiptNumber, STORE_SALES_MESSAGES.receiptNumberTooLong),
})

/** The schema of the Sales Settings form. */
export const storeSalesSettingSchema = z.object({
  taxRate: z.string().trim().min(1, STORE_SALES_MESSAGES.taxRateRequired).refine((text) => isAmountBetween(text, 0, STORE_SALES_FIELD_LIMITS.percentMax), STORE_SALES_MESSAGES.taxRateInvalid),
  receiptPrefix: z.string().trim().min(1, STORE_SALES_MESSAGES.receiptPrefixRequired).max(STORE_SALES_FIELD_LIMITS.receiptPrefix, STORE_SALES_MESSAGES.receiptPrefixTooLong),
  receiptFooter: z.string().trim().max(STORE_SALES_FIELD_LIMITS.receiptFooter, STORE_SALES_MESSAGES.receiptFooterTooLong),
  returnPeriodDays: z.string().trim().refine((text) => text === '' || isWholeNumberBetween(text, 0, STORE_SALES_FIELD_LIMITS.returnPeriodMax), STORE_SALES_MESSAGES.returnPeriodInvalid),
  staffMaxDiscountPercent: z.string().trim().min(1, STORE_SALES_MESSAGES.staffDiscountRequired).refine((text) => isAmountBetween(text, 0, STORE_SALES_FIELD_LIMITS.percentMax), STORE_SALES_MESSAGES.staffDiscountInvalid),
})
