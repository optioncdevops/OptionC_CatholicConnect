import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'

/** The column sizes and ranges of Event.InKindItem and Event.InKindGift (`InKindLimits` of the Event API); the API validator is authoritative. */
export const INKIND_FIELD_LIMITS = Object.freeze({
  itemName: 50,
  requiredMin: 0,
  quantityMin: 1,
  quantityMax: 99999,
  donorName: 100,
  donorRole: 50,
} as const)

/** The texts of the form rules: the same as the API validators (`InKindItemDTOValidator`, `InKindGiftDTOValidator`). */
export const INKIND_MESSAGES = Object.freeze({
  itemNameRequired: 'Item Name Is Required And Must Be At Most 50 Characters.',
  requiredQuantityInvalid: 'Required Quantity Must Be A Whole Number Between 0 And 99,999.',
  donorNameRequired: 'Donor Name Is Required And Must Be At Most 100 Characters.',
  donorRoleTooLong: 'Role Must Be At Most 50 Characters.',
  quantityInvalid: 'Quantity Must Be A Whole Number Between 1 And 99,999.',
  giftDateInvalid: 'Gift Date Is Required And Cannot Be In The Future.',
} as const)

const DATE_PATTERN = /^\d{4}-\d{2}-\d{2}$/

/** True when `value` is a whole number in `min` to 99,999; `undefined` (empty) is not. */
const isWholeQuantity = (value: number | undefined, min: number): boolean =>
  value !== undefined && Number.isInteger(value) && value >= min && value <= INKIND_FIELD_LIMITS.quantityMax

/** Form rules of the item form, a preview of the API validator with the same texts; the API also checks the name against the event's items. */
export const inKindItemSchema = z.object({
  name: z.string().trim().min(1, INKIND_MESSAGES.itemNameRequired).max(INKIND_FIELD_LIMITS.itemName, INKIND_MESSAGES.itemNameRequired),
  requiredQuantity: z.number().optional().superRefine((value, ctx) => {
    if (!isWholeQuantity(value, INKIND_FIELD_LIMITS.requiredMin)) ctx.addIssue({ code: 'custom', message: INKIND_MESSAGES.requiredQuantityInvalid })
  }),
})

/** Form rules of the gift form: the gift date is not after today (the API checks it in the event's time zone, and that the item is active). */
export const inKindGiftSchema = z.object({
  donorName: z.string().trim().min(1, INKIND_MESSAGES.donorNameRequired).max(INKIND_FIELD_LIMITS.donorName, INKIND_MESSAGES.donorNameRequired),
  donorRole: z.string().trim().max(INKIND_FIELD_LIMITS.donorRole, INKIND_MESSAGES.donorRoleTooLong),
  quantity: z.number().optional().superRefine((value, ctx) => {
    if (!isWholeQuantity(value, INKIND_FIELD_LIMITS.quantityMin)) ctx.addIssue({ code: 'custom', message: INKIND_MESSAGES.quantityInvalid })
  }),
  giftDate: z.string().refine((value) => DATE_PATTERN.test(value) && !isFutureIsoDate(value), INKIND_MESSAGES.giftDateInvalid),
})
