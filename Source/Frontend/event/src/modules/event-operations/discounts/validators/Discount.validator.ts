import { z } from 'zod'
import { toPositiveInt } from '@app/utilities/valueConvert'

/** The column sizes and ranges of Event.Discount (`DiscountLimits` of the Event API); the API validator is authoritative. */
export const DISCOUNT_FIELD_LIMITS = Object.freeze({
  code: 30,
  quantityMin: 1,
  quantityMax: 99,
  quantityStep: 1,
  reductionMin: 0,
  reductionMax: 999999.99,
  reductionStep: 0.01,
  percentageMin: 0,
  percentageMax: 100,
  percentageStep: 0.01,
  ticketNumbers: 30,
  usageLimitMin: 1,
  usageLimitMax: 99999,
  usageLimitStep: 1,
  previewQuantityMin: 1,
  previewQuantityMax: 100,
  previewQuantityStep: 1,
} as const)

/** The fixed lists of the API as the form holds them (text): the offer type (1 Buy X Get Y Free, 2 Reduction, 3 Percentage) and applies-to (1 All Tickets, 2 Specific Tickets, 3 Ticket Range). */
export const DISCOUNT_CODES = Object.freeze({
  buyGetFree: '1',
  reduction: '2',
  percentage: '3',
  allTickets: '1',
  specificTickets: '2',
  ticketRange: '3',
} as const)

/** The texts of the form rules: the same as the API validators (`DiscountDTOValidator`, `PricePreviewQueryDTOValidator`) and its result codes. */
export const DISCOUNT_MESSAGES = Object.freeze({
  ticketRequired: 'Ticket is required.',
  codeRequired: 'Discount code is required.',
  codeTooLong: 'Discount code must be at most 30 characters.',
  codeInvalid: 'Discount code can only contain letters and digits, with no spaces or symbols.',
  offerTypeInvalid: 'Discount type must be buy x get y free, reduction or percentage.',
  buyQuantityRequired: 'Quantity to buy is required.',
  getQuantityRequired: 'Quantity to get free is required.',
  reductionRequired: 'Discount value is required.',
  percentageRequired: 'Discount percentage is required.',
  ticketNumbersRequired: 'Ticket numbers is required.',
  ticketRangeRequired: 'Ticket range is required.',
  quantitiesRange: 'Quantity to buy and quantity to get must be between 1 and 99.',
  reductionRange: 'Discount value must be greater than 0 and at most 999,999.99.',
  percentageRange: 'Discount percentage must be greater than 0 and at most 100.',
  appliesToInvalid: 'Applies to must be all tickets, specific tickets or a ticket range.',
  ticketNumbersInvalid: 'Ticket numbers must be numbers above 0 separated by commas, like 1,2,5.',
  ticketRangeInvalid: 'Ticket range must be two numbers above 0 like 1-10, the first not above the second.',
  ticketNumbersTooLong: 'Ticket numbers must be at most 30 characters.',
  validFromInvalid: 'Valid from is not a valid date.',
  validToInvalid: 'Valid to is not a valid date.',
  validToBeforeFrom: 'Valid to cannot be before valid from.',
  usageLimitRange: 'Usage limit must be between 1 and 99,999.',
  usageLimitRequired: 'Number of orders is required when the usage is limited.',
  previewTicketRequired: 'Ticket is required.',
  previewQuantityRange: 'Quantity must be between 1 and 100.',
} as const)

const DATE_PATTERN = /^\d{4}-\d{2}-\d{2}$/
const CODE_PATTERN = /^[A-Za-z0-9]+$/
const NUMBER_LIST_PATTERN = /^[1-9]\d*(,[1-9]\d*)*$/
const RANGE_PATTERN = /^[1-9]\d*-[1-9]\d*$/

/** The problems of the price preview inputs: the ticket must be chosen and the quantity a whole number from 1 to 100; an acceptable input has no entry. */
export interface PricePreviewProblems {
  ticket?: string
  quantity?: string
}

/** Checks the inputs of the price preview before the call (the API checks them again, and the quantity against the tickets per order of the ticket). */
export const validatePricePreview = (ticketId: string | null, quantity: number | undefined): PricePreviewProblems => ({
  ticket: ticketId ? undefined : DISCOUNT_MESSAGES.previewTicketRequired,
  quantity:
    quantity === undefined || !Number.isInteger(quantity) || quantity < DISCOUNT_FIELD_LIMITS.previewQuantityMin || quantity > DISCOUNT_FIELD_LIMITS.previewQuantityMax
      ? DISCOUNT_MESSAGES.previewQuantityRange
      : undefined,
})

/** True when `value` is a whole number in the range of the buy and get quantities (1 to 99). */
const isQuantity = (value: number | undefined): boolean =>
  value !== undefined && Number.isInteger(value) && value >= DISCOUNT_FIELD_LIMITS.quantityMin && value <= DISCOUNT_FIELD_LIMITS.quantityMax

/** True when `text` is a range `a-b` of two numbers above 0 with a not above b. */
const isRange = (text: string): boolean => {
  if (!RANGE_PATTERN.test(text)) return false
  const [from, to] = text.split('-')
  const first = toPositiveInt(from)
  const second = toPositiveInt(to)
  return first !== undefined && second !== undefined && first <= second
}

/**
 * Form rules of the discount form, a preview of the API validator with the same texts: the ticket, the code, the offer type with its own fields
 * (buy and get quantities, a reduction or a percentage), who the offer applies to (all, specific numbers or a range), the validity window and the
 * usage limit. The API also refuses a free ticket, a reduction not below the price, numbers above the ticket quantity, a code already used and a
 * ticket number that already has another discount.
 */
export const discountSchema = z
  .object({
    ticketId: z.string().min(1, DISCOUNT_MESSAGES.ticketRequired),
    code: z.string().trim().min(1, DISCOUNT_MESSAGES.codeRequired).max(DISCOUNT_FIELD_LIMITS.code, DISCOUNT_MESSAGES.codeTooLong).regex(CODE_PATTERN, DISCOUNT_MESSAGES.codeInvalid),
    offerType: z.string().refine((value) => value === DISCOUNT_CODES.buyGetFree || value === DISCOUNT_CODES.reduction || value === DISCOUNT_CODES.percentage, DISCOUNT_MESSAGES.offerTypeInvalid),
    buyQuantity: z.number().optional(),
    getQuantity: z.number().optional(),
    value: z.number().optional(),
    appliesTo: z.string(),
    ticketNumbers: z.string().trim(),
    validFrom: z.string().refine((value) => value === '' || DATE_PATTERN.test(value), DISCOUNT_MESSAGES.validFromInvalid),
    validTo: z.string().refine((value) => value === '' || DATE_PATTERN.test(value), DISCOUNT_MESSAGES.validToInvalid),
    limitType: z.enum(['none', 'limit'] as const),
    usageLimit: z.number().optional(),
  })
  .superRefine((v, ctx) => {
    if (v.offerType === DISCOUNT_CODES.buyGetFree) {
      if (v.buyQuantity === undefined) ctx.addIssue({ code: 'custom', path: ['buyQuantity'], message: DISCOUNT_MESSAGES.buyQuantityRequired })
      else if (!isQuantity(v.buyQuantity)) ctx.addIssue({ code: 'custom', path: ['buyQuantity'], message: DISCOUNT_MESSAGES.quantitiesRange })
      if (v.getQuantity === undefined) ctx.addIssue({ code: 'custom', path: ['getQuantity'], message: DISCOUNT_MESSAGES.getQuantityRequired })
      else if (!isQuantity(v.getQuantity)) ctx.addIssue({ code: 'custom', path: ['getQuantity'], message: DISCOUNT_MESSAGES.quantitiesRange })
    } else {
      const isReduction = v.offerType === DISCOUNT_CODES.reduction
      const max = isReduction ? DISCOUNT_FIELD_LIMITS.reductionMax : DISCOUNT_FIELD_LIMITS.percentageMax
      if (v.value === undefined) {
        ctx.addIssue({ code: 'custom', path: ['value'], message: isReduction ? DISCOUNT_MESSAGES.reductionRequired : DISCOUNT_MESSAGES.percentageRequired })
      } else if (v.value <= DISCOUNT_FIELD_LIMITS.reductionMin || v.value > max) {
        ctx.addIssue({ code: 'custom', path: ['value'], message: isReduction ? DISCOUNT_MESSAGES.reductionRange : DISCOUNT_MESSAGES.percentageRange })
      }
      if (v.appliesTo !== DISCOUNT_CODES.allTickets && v.appliesTo !== DISCOUNT_CODES.specificTickets && v.appliesTo !== DISCOUNT_CODES.ticketRange) {
        ctx.addIssue({ code: 'custom', path: ['appliesTo'], message: DISCOUNT_MESSAGES.appliesToInvalid })
      } else if (v.appliesTo === DISCOUNT_CODES.specificTickets) {
        if (v.ticketNumbers === '') ctx.addIssue({ code: 'custom', path: ['ticketNumbers'], message: DISCOUNT_MESSAGES.ticketNumbersRequired })
        else if (v.ticketNumbers.length > DISCOUNT_FIELD_LIMITS.ticketNumbers) ctx.addIssue({ code: 'custom', path: ['ticketNumbers'], message: DISCOUNT_MESSAGES.ticketNumbersTooLong })
        else if (!NUMBER_LIST_PATTERN.test(v.ticketNumbers)) ctx.addIssue({ code: 'custom', path: ['ticketNumbers'], message: DISCOUNT_MESSAGES.ticketNumbersInvalid })
      } else if (v.appliesTo === DISCOUNT_CODES.ticketRange) {
        if (v.ticketNumbers === '') ctx.addIssue({ code: 'custom', path: ['ticketNumbers'], message: DISCOUNT_MESSAGES.ticketRangeRequired })
        else if (v.ticketNumbers.length > DISCOUNT_FIELD_LIMITS.ticketNumbers) ctx.addIssue({ code: 'custom', path: ['ticketNumbers'], message: DISCOUNT_MESSAGES.ticketNumbersTooLong })
        else if (!isRange(v.ticketNumbers)) ctx.addIssue({ code: 'custom', path: ['ticketNumbers'], message: DISCOUNT_MESSAGES.ticketRangeInvalid })
      }
    }
    if (DATE_PATTERN.test(v.validFrom) && DATE_PATTERN.test(v.validTo) && v.validTo < v.validFrom) {
      ctx.addIssue({ code: 'custom', path: ['validTo'], message: DISCOUNT_MESSAGES.validToBeforeFrom })
    }
    if (v.limitType === 'none') return
    const limit = v.usageLimit
    if (limit === undefined) {
      ctx.addIssue({ code: 'custom', path: ['usageLimit'], message: DISCOUNT_MESSAGES.usageLimitRequired })
      return
    }
    if (!Number.isInteger(limit) || limit < DISCOUNT_FIELD_LIMITS.usageLimitMin || limit > DISCOUNT_FIELD_LIMITS.usageLimitMax) {
      ctx.addIssue({ code: 'custom', path: ['usageLimit'], message: DISCOUNT_MESSAGES.usageLimitRange })
    }
  })
