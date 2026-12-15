import { z } from 'zod'
import { splitList } from '@app/utilities/valueConvert'
import type { StoreDeliveryAddressFormValues, StoreDeliveryReturnFormValues } from '../types/StoreDelivery.types'
import type { StoreCartFormValues } from '../types/StoreOrders.types'
import { AMOUNT } from './StoreSales.validator'
import { STORE_FULFILMENT, STORE_ORDER_FIELD_LIMITS, STORE_ORDER_MESSAGES } from './StoreOrders.validator'

/** The column sizes of the Phase E tables (script 588: `StoreDelivery`, `StoreDeliveryZone`, `StoreDeliverySetting`) and the limits of the delivery procedures; the API validators are authoritative. */
export const STORE_DELIVERY_FIELD_LIMITS = Object.freeze({
  recipientName: 100,
  phone: 30,
  phoneMin: 5,
  addressLine: 120,
  city: 80,
  state: 50,
  zip: 10,
  zipMin: 3,
  instructions: 300,
  carrier: 60,
  trackingNumber: 80,
  reason: 300,
  note: 300,
  zoneName: 80,
  zipPrefixes: 200,
  zipPrefixMin: 3,
  zipPrefixMax: 10,
  zipPrefixCount: 40,
  feeMax: 99999999.99,
  feeText: 11,
  deliveryNote: 500,
} as const)

/** The sort keys of the delivery lists (the keys the API whitelists). */
export const STORE_DELIVERY_SORT = Object.freeze({
  queue: { date: 'date', number: 'number', status: 'status' },
  zones: { name: 'name', fee: 'fee' },
} as const)

/** The texts of the form rules (the same as the API validators). A required field that is empty shows only its Is Required text. */
export const STORE_DELIVERY_MESSAGES = Object.freeze({
  recipientNameRequired: 'Recipient Name Is Required.',
  dateRangeInvalid: 'The End Date Must Not Be Before The Start Date.',
  recipientNameTooLong: 'Recipient Name Must Be 100 Characters Or Fewer.',
  phoneRequired: 'Phone Is Required.',
  phoneInvalid: 'Enter A Phone Number As (999) 999-9999.',
  addressLine1Required: 'Address Line 1 Is Required.',
  addressLine1TooLong: 'Address Line 1 Must Be 120 Characters Or Fewer.',
  addressLine2TooLong: 'Address Line 2 Must Be 120 Characters Or Fewer.',
  cityRequired: 'City Is Required.',
  cityTooLong: 'City Must Be 80 Characters Or Fewer.',
  stateRequired: 'State Is Required.',
  stateTooLong: 'State Must Be 50 Characters Or Fewer.',
  zipRequired: 'ZIP Code Is Required.',
  zipInvalid: 'Enter A Valid Zip Code.',
  instructionsTooLong: 'Delivery Instructions Must Be 300 Characters Or Fewer.',
  carrierRequired: 'Carrier Is Required.',
  carrierTooLong: 'Carrier Must Be 60 Characters Or Fewer.',
  trackingNumberTooLong: 'Tracking Number Must Be 80 Characters Or Fewer.',
  noteTooLong: 'Note Must Be 300 Characters Or Fewer.',
  noteRequiredForDamaged: 'Note Is Required When An Item Is Damaged.',
  reasonRequired: 'Reason Is Required.',
  reasonTooLong: 'Reason Must Be 300 Characters Or Fewer.',
  zoneNameRequired: 'Zone Name Is Required.',
  zoneNameTooLong: 'Zone Name Must Be 80 Characters Or Fewer.',
  zipPrefixesRequired: 'ZIP Prefixes Is Required.',
  zipPrefixesInvalid: 'Each ZIP Prefix Must Be 3 To 10 Characters: Letters, Digits Or Hyphens, Separated By Commas.',
  zipPrefixesTooMany: 'A Zone Can Have At Most 40 ZIP Prefixes.',
  zipPrefixesTooLong: 'ZIP Prefixes Must Be 200 Characters Or Fewer.',
  feeRequired: 'Delivery Fee Is Required.',
  feeInvalid: 'Delivery Fee Must Be An Amount With Two Decimals At Most, From 0 To 99999999.99.',
  freeAboveInvalid: 'Free Above Must Be An Amount Above 0 With Two Decimals At Most, Up To 99999999.99.',
  deliveryNoteTooLong: 'Delivery Note Must Be 500 Characters Or Fewer.',
  notesTooLong: 'Notes Must Be 300 Characters Or Fewer.',
} as const)

/** The limit and the text of the notes of the Delivered form (`MarkDelivered` takes 300 characters, a pickup completion 500). */
export const STORE_DELIVERED_NOTES = Object.freeze({ max: STORE_DELIVERY_FIELD_LIMITS.note, message: STORE_DELIVERY_MESSAGES.notesTooLong } as const)

/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE = /^\(\d{3}\) \d{3}-\d{4}$/
/** A US zip code as the form shapes it while it is typed: `12345` or `12345-6789`. */
const ZIP = /^\d{5}(-\d{4})?$/
const ZIP_PREFIX = /^[A-Za-z0-9-]+$/

/** True when the text is a complete US zip code (`12345` or `12345-6789`); used before the fee for a ZIP is asked. */
export const isValidDeliveryZip = (text: string): boolean => {
  const zip = text.trim()
  return ZIP.test(zip)
}

/** True when the text is an amount with two decimals at most from 0 to the largest fee. */
const isFeeAmount = (text: string): boolean => AMOUNT.test(text) && Number(text) <= STORE_DELIVERY_FIELD_LIMITS.feeMax

/** One broken rule of the address: the field and the text under it. */
export interface DeliveryAddressIssue {
  field: keyof StoreDeliveryAddressFormValues
  message: string
}

/** The broken rules of a delivery address (an empty required field gives only its Is Required text). A preview: the server checks the same rules. */
export const deliveryAddressIssues = (v: StoreDeliveryAddressFormValues): DeliveryAddressIssue[] => {
  const issues: DeliveryAddressIssue[] = []
  const limits = STORE_DELIVERY_FIELD_LIMITS
  const messages = STORE_DELIVERY_MESSAGES
  const recipientName = v.recipientName.trim()
  if (recipientName === '') issues.push({ field: 'recipientName', message: messages.recipientNameRequired })
  else if (recipientName.length > limits.recipientName) issues.push({ field: 'recipientName', message: messages.recipientNameTooLong })
  const phone = v.phone.trim()
  if (phone === '') issues.push({ field: 'phone', message: messages.phoneRequired })
  else if (!PHONE.test(phone)) issues.push({ field: 'phone', message: messages.phoneInvalid })
  const line1 = v.addressLine1.trim()
  if (line1 === '') issues.push({ field: 'addressLine1', message: messages.addressLine1Required })
  else if (line1.length > limits.addressLine) issues.push({ field: 'addressLine1', message: messages.addressLine1TooLong })
  if (v.addressLine2.trim().length > limits.addressLine) issues.push({ field: 'addressLine2', message: messages.addressLine2TooLong })
  const city = v.city.trim()
  if (city === '') issues.push({ field: 'city', message: messages.cityRequired })
  else if (city.length > limits.city) issues.push({ field: 'city', message: messages.cityTooLong })
  const state = v.state.trim()
  if (state === '') issues.push({ field: 'state', message: messages.stateRequired })
  else if (state.length > limits.state) issues.push({ field: 'state', message: messages.stateTooLong })
  const zip = v.zip.trim()
  if (zip === '') issues.push({ field: 'zip', message: messages.zipRequired })
  else if (!isValidDeliveryZip(zip)) issues.push({ field: 'zip', message: messages.zipInvalid })
  if (v.instructions.trim().length > limits.instructions) issues.push({ field: 'instructions', message: messages.instructionsTooLong })
  return issues
}

/** The two choices of whom the order is for: the member (`self`) or another person (`other`, a gift). */
export const STORE_GIFT_MODE = Object.freeze({ self: 'self', other: 'other' } as const)

/** The rules of the gift fields (checked only when the member chooses another person): the name and e-mail address are required, an empty field shows only its Is Required text. */
export const giftIssues = (v: StoreCartFormValues): { field: 'giftRecipientName' | 'giftRecipientEmail' | 'giftRecipientPhone'; message: string }[] => {
  const issues: { field: 'giftRecipientName' | 'giftRecipientEmail' | 'giftRecipientPhone'; message: string }[] = []
  const name = v.giftRecipientName.trim()
  const email = v.giftRecipientEmail.trim()
  if (name === '') issues.push({ field: 'giftRecipientName', message: STORE_ORDER_MESSAGES.giftRecipientNameRequired })
  else if (name.length > STORE_ORDER_FIELD_LIMITS.giftRecipientName) issues.push({ field: 'giftRecipientName', message: STORE_ORDER_MESSAGES.giftRecipientNameTooLong })
  if (email === '') issues.push({ field: 'giftRecipientEmail', message: STORE_ORDER_MESSAGES.giftRecipientEmailRequired })
  else if (email.length > STORE_ORDER_FIELD_LIMITS.giftRecipientEmail || !z.email().safeParse(email).success) issues.push({ field: 'giftRecipientEmail', message: STORE_ORDER_MESSAGES.giftRecipientEmailInvalid })
  const phone = v.giftRecipientPhone.trim()
  if (phone === '') issues.push({ field: 'giftRecipientPhone', message: STORE_ORDER_MESSAGES.giftRecipientPhoneRequired })
  else if (!PHONE.test(phone)) issues.push({ field: 'giftRecipientPhone', message: STORE_ORDER_MESSAGES.giftRecipientPhoneInvalid })
  return issues
}

/** The schema of the cart form: the member's note and, for a delivery, the address (a pickup ignores it). */
export const storeCartSchema = z
  .object({
    notes: z.string().trim().max(STORE_ORDER_FIELD_LIMITS.orderNotes, STORE_ORDER_MESSAGES.notesTooLong),
    fulfilmentType: z.string(),
    paymentMode: z.string(),
    recipientName: z.string(),
    phone: z.string(),
    addressLine1: z.string(),
    addressLine2: z.string(),
    city: z.string(),
    state: z.string(),
    zip: z.string(),
    instructions: z.string(),
    giftMode: z.string(),
    giftRecipientName: z.string(),
    giftRecipientEmail: z.string(),
    giftRecipientPhone: z.string(),
    giftMessage: z.string().trim().max(STORE_ORDER_FIELD_LIMITS.giftMessage, STORE_ORDER_MESSAGES.giftMessageTooLong),
  })
  .superRefine((v: StoreCartFormValues, ctx) => {
    if (v.giftMode === STORE_GIFT_MODE.other) giftIssues(v).forEach((issue) => { ctx.addIssue({ code: 'custom', path: [issue.field], message: issue.message }) })
    if (v.fulfilmentType !== String(STORE_FULFILMENT.delivery)) return
    deliveryAddressIssues(v).forEach((issue) => { ctx.addIssue({ code: 'custom', path: [issue.field], message: issue.message }) })
  })

/** The schema of the Ship form: the carrier is required; the tracking number and the note are optional. */
export const storeDeliveryShipSchema = z.object({
  carrier: z.string().trim().min(1, STORE_DELIVERY_MESSAGES.carrierRequired).max(STORE_DELIVERY_FIELD_LIMITS.carrier, STORE_DELIVERY_MESSAGES.carrierTooLong),
  trackingNumber: z.string().trim().max(STORE_DELIVERY_FIELD_LIMITS.trackingNumber, STORE_DELIVERY_MESSAGES.trackingNumberTooLong),
  note: z.string().trim().max(STORE_DELIVERY_FIELD_LIMITS.note, STORE_DELIVERY_MESSAGES.noteTooLong),
})

/** The schema of the Delivery Failed form: the reason is required. */
export const storeDeliveryFailedSchema = z.object({
  reason: z.string().trim().min(1, STORE_DELIVERY_MESSAGES.reasonRequired).max(STORE_DELIVERY_FIELD_LIMITS.reason, STORE_DELIVERY_MESSAGES.reasonTooLong),
})

/** The schema of the Return To Parish form: a note is required once an item is marked damaged. */
export const storeDeliveryReturnSchema = z
  .object({
    damagedItemIds: z.array(z.string()),
    note: z.string().trim().max(STORE_DELIVERY_FIELD_LIMITS.note, STORE_DELIVERY_MESSAGES.noteTooLong),
  })
  .superRefine((v: StoreDeliveryReturnFormValues, ctx) => {
    if (v.damagedItemIds.length > 0 && v.note.trim() === '') ctx.addIssue({ code: 'custom', path: ['note'], message: STORE_DELIVERY_MESSAGES.noteRequiredForDamaged })
  })

/** The schema of the Delivery Zone form: a name, the ZIP prefixes (comma separated), the fee (0 allowed) and an optional free-above amount. */
export const storeDeliveryZoneSchema = z
  .object({
    name: z.string().trim().min(1, STORE_DELIVERY_MESSAGES.zoneNameRequired).max(STORE_DELIVERY_FIELD_LIMITS.zoneName, STORE_DELIVERY_MESSAGES.zoneNameTooLong),
    zipPrefixes: z.string().trim().min(1, STORE_DELIVERY_MESSAGES.zipPrefixesRequired),
    fee: z.string().trim().min(1, STORE_DELIVERY_MESSAGES.feeRequired).refine(isFeeAmount, STORE_DELIVERY_MESSAGES.feeInvalid),
    freeAbove: z.string().trim().refine((text) => text === '' || (isFeeAmount(text) && Number(text) > 0), STORE_DELIVERY_MESSAGES.freeAboveInvalid),
    isActive: z.boolean(),
  })
  .superRefine((v, ctx) => {
    const text = v.zipPrefixes.trim()
    if (text === '') return
    const prefixes = splitList(text)
    if (text.length > STORE_DELIVERY_FIELD_LIMITS.zipPrefixes) ctx.addIssue({ code: 'custom', path: ['zipPrefixes'], message: STORE_DELIVERY_MESSAGES.zipPrefixesTooLong })
    else if (prefixes.length > STORE_DELIVERY_FIELD_LIMITS.zipPrefixCount) ctx.addIssue({ code: 'custom', path: ['zipPrefixes'], message: STORE_DELIVERY_MESSAGES.zipPrefixesTooMany })
    else if (prefixes.length === 0 || prefixes.some((prefix) => prefix.length < STORE_DELIVERY_FIELD_LIMITS.zipPrefixMin || prefix.length > STORE_DELIVERY_FIELD_LIMITS.zipPrefixMax || !ZIP_PREFIX.test(prefix))) {
      ctx.addIssue({ code: 'custom', path: ['zipPrefixes'], message: STORE_DELIVERY_MESSAGES.zipPrefixesInvalid })
    }
  })

/** The message of a report range whose end is before its start (days as `yyyy-MM-dd`), or `undefined` when the range is fine or open. */
export const deliveryDateRangeError = (dateFrom: string, dateTo: string): string | undefined =>
  dateFrom !== '' && dateTo !== '' && dateTo < dateFrom ? STORE_DELIVERY_MESSAGES.dateRangeInvalid : undefined
