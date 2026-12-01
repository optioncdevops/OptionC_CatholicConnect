import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'

/** Column sizes of Donor.Event / Donor.EventItem and the limits of the API's `EventFormValidator` (phase 2 API contract); the API validator is authoritative. */
export const EVENT_FIELD_LIMITS = Object.freeze({
  eventName: 50,
  description: 500,
  location: 50,
  targetAmountMin: 0,
  targetAmountMax: 999_999_999.99,
  itemsMax: 50,
  itemName: 50,
  quantityMin: 1,
  quantityMax: 99_999,
  purpose: 500,
} as const)

/** The images the API accepts (`Event/UploadImage`: PNG or JPG, at most 1 MB, at most 5 per event; the server also checks the content). */
export const EVENT_FILE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'], maxImages: 5 } as const)

/** The status ids an event may have (1 Planning, 2 Active, 3 Completed, 4 Suspended). */
export const EVENT_STATUS_IDS = Object.freeze(['1', '2', '3', '4'] as const)

/** The texts of the forms: the API's own texts, Title Case sentences that name the field. */
export const EVENT_MESSAGES = Object.freeze({
  eventNameRequired: 'Event Name Is Required.',
  eventNameTooLong: `Event Name Must Be At Most ${String(EVENT_FIELD_LIMITS.eventName)} Characters.`,
  descriptionRequired: 'Description Is Required.',
  descriptionTooLong: `Description Must Be At Most ${String(EVENT_FIELD_LIMITS.description)} Characters.`,
  startDateRequired: 'Start Date Is Required.',
  startDateBeforeToday: 'Start Date Cannot Be Before Today.',
  startTimeRequired: 'Start Time Is Required.',
  endDateRequired: 'End Date Is Required.',
  endDateBeforeStart: 'End Date Cannot Be Less Than Start Date.',
  endTimeRequired: 'End Time Is Required.',
  endTimeBeforeStart: 'End Time Must Be After Start Time.',
  locationRequired: 'Location Is Required.',
  locationTooLong: `Location Must Be At Most ${String(EVENT_FIELD_LIMITS.location)} Characters.`,
  targetAmountRange: 'Target Amount Must Be Between 0 And 999,999,999.99.',
  targetAmountDecimals: 'Target Amount Can Have At Most Two Decimals.',
  targetAmountRequired: 'Target Amount Is Required For A Fund Raising Event.',
  statusRequired: 'Status Is Required.',
  statusInvalid: 'Select A Valid Status.',
  itemsTooMany: `An Event Can Have At Most ${String(EVENT_FIELD_LIMITS.itemsMax)} Items.`,
  itemNameDuplicate: 'Each Item Name Can Be Used Only Once In An Event.',
  itemNameRequired: 'Item Name Is Required.',
  itemNameTooLong: `Item Name Must Be At Most ${String(EVENT_FIELD_LIMITS.itemName)} Characters.`,
  quantityRequired: 'Required Quantity Is Required.',
  quantityRange: 'Required Quantity Must Be Between 1 And 99,999.',
  purposeTooLong: `Item Purpose Must Be At Most ${String(EVENT_FIELD_LIMITS.purpose)} Characters.`,
  itemDateRange: 'Item End Date Cannot Be Less Than Item Start Date.',
  imageType: 'Upload A PNG Or JPG Image.',
  imageTooLarge: `Image Must Be At Most ${String(EVENT_FILE_LIMITS.maxSizeMb)} MB.`,
  imagesTooMany: `An Event Can Have At Most ${String(EVENT_FILE_LIMITS.maxImages)} Images.`,
} as const)

const extensionOf = (name: string) => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with a chosen image (its type or its size), or `undefined` when the file is acceptable. */
export const validateEventImage = (file: File): string | undefined => {
  if (!EVENT_FILE_LIMITS.extensions.some((extension) => extension === extensionOf(file.name))) return EVENT_MESSAGES.imageType
  if (file.size > megabytesToBytes(EVENT_FILE_LIMITS.maxSizeMb)) return EVENT_MESSAGES.imageTooLarge
  return undefined
}

/** True when an event that already has `count` images can take one more. */
export const canAddEventImage = (count: number): boolean => count < EVENT_FILE_LIMITS.maxImages

/** True when the start-date filter range is empty on one side or ordered. */
export const isValidDateRange = (from: string, to: string): boolean => from === '' || to === '' || to >= from

/** True when the amount has at most two decimals. */
const hasTwoDecimalsAtMost = (value: number): boolean => Math.abs(value * 100 - Math.round(value * 100)) < 1e-6

const requiredText = (required: string, tooLong: string, max: number) => z.string().trim().min(1, required).max(max, tooLong)

const itemSchema = z
  .object({
    rowKey: z.string(),
    itemId: z.number().nullable(),
    itemName: requiredText(EVENT_MESSAGES.itemNameRequired, EVENT_MESSAGES.itemNameTooLong, EVENT_FIELD_LIMITS.itemName),
    requiredQuantity: z.number().or(z.undefined()),
    purpose: z.string().max(EVENT_FIELD_LIMITS.purpose, EVENT_MESSAGES.purposeTooLong),
    dateFrom: z.string(),
    dateTo: z.string(),
    isActive: z.boolean(),
  })
  .superRefine((item, ctx) => {
    const quantity = item.requiredQuantity
    if (quantity === undefined) {
      ctx.addIssue({ code: 'custom', path: ['requiredQuantity'], message: EVENT_MESSAGES.quantityRequired })
    } else if (!Number.isInteger(quantity) || quantity < EVENT_FIELD_LIMITS.quantityMin || quantity > EVENT_FIELD_LIMITS.quantityMax) {
      ctx.addIssue({ code: 'custom', path: ['requiredQuantity'], message: EVENT_MESSAGES.quantityRange })
    }
    if (!isValidDateRange(item.dateFrom, item.dateTo)) ctx.addIssue({ code: 'custom', path: ['dateTo'], message: EVENT_MESSAGES.itemDateRange })
  })

/**
 * The schema of the event form, a preview of the API validator with the same texts. `isNew` adds the rule that the start date is not before
 * `today` (`yyyy-MM-dd`), as the API does on a create only. The server stays authoritative (it also checks the name is unique in the organisation).
 */
export const eventSchema = (isNew: boolean, today: string) =>
  z
    .object({
      eventName: requiredText(EVENT_MESSAGES.eventNameRequired, EVENT_MESSAGES.eventNameTooLong, EVENT_FIELD_LIMITS.eventName),
      description: requiredText(EVENT_MESSAGES.descriptionRequired, EVENT_MESSAGES.descriptionTooLong, EVENT_FIELD_LIMITS.description),
      startDate: z.string().min(1, EVENT_MESSAGES.startDateRequired),
      startTime: z.string().min(1, EVENT_MESSAGES.startTimeRequired),
      endDate: z.string().min(1, EVENT_MESSAGES.endDateRequired),
      endTime: z.string().min(1, EVENT_MESSAGES.endTimeRequired),
      location: requiredText(EVENT_MESSAGES.locationRequired, EVENT_MESSAGES.locationTooLong, EVENT_FIELD_LIMITS.location),
      statusId: z.string().min(1, EVENT_MESSAGES.statusRequired).refine((value) => EVENT_STATUS_IDS.some((id) => id === value), EVENT_MESSAGES.statusInvalid),
      isFundRaising: z.boolean(),
      targetAmount: z.number().or(z.undefined()),
      isGlobalShare: z.boolean(),
      items: z.array(itemSchema).max(EVENT_FIELD_LIMITS.itemsMax, EVENT_MESSAGES.itemsTooMany),
    })
    .superRefine((values, ctx) => {
      if (isNew && values.startDate !== '' && values.startDate < today) ctx.addIssue({ code: 'custom', path: ['startDate'], message: EVENT_MESSAGES.startDateBeforeToday })
      if (values.startDate !== '' && values.endDate !== '') {
        if (values.endDate < values.startDate) ctx.addIssue({ code: 'custom', path: ['endDate'], message: EVENT_MESSAGES.endDateBeforeStart })
        else if (values.endDate === values.startDate && values.startTime !== '' && values.endTime !== '' && values.endTime <= values.startTime) {
          ctx.addIssue({ code: 'custom', path: ['endTime'], message: EVENT_MESSAGES.endTimeBeforeStart })
        }
      }
      if (values.isFundRaising) {
        const amount = values.targetAmount
        if (amount === undefined || amount === 0) ctx.addIssue({ code: 'custom', path: ['targetAmount'], message: EVENT_MESSAGES.targetAmountRequired })
        else if (amount < EVENT_FIELD_LIMITS.targetAmountMin || amount > EVENT_FIELD_LIMITS.targetAmountMax) ctx.addIssue({ code: 'custom', path: ['targetAmount'], message: EVENT_MESSAGES.targetAmountRange })
        else if (!hasTwoDecimalsAtMost(amount)) ctx.addIssue({ code: 'custom', path: ['targetAmount'], message: EVENT_MESSAGES.targetAmountDecimals })
      }
      const seen = new Set<string>()
      values.items.forEach((item, index) => {
        const name = item.itemName.trim().toLowerCase()
        if (name === '') return
        if (seen.has(name)) ctx.addIssue({ code: 'custom', path: ['items', index, 'itemName'], message: EVENT_MESSAGES.itemNameDuplicate })
        seen.add(name)
      })
    })
