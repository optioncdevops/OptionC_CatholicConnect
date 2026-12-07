import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'

/** The column sizes and ranges of Event.Sponsor (`SponsorLimits` of the Event API); the API validator is authoritative. */
export const SPONSOR_FIELD_LIMITS = Object.freeze({
  name: 100,
  itemName: 150,
  amountMin: 0,
  amountMax: 9999999.99,
  amountStep: 0.01,
  itemCountMin: 1,
  itemCountMax: 99999999,
  itemCountStep: 1,
} as const)

/** The codes of the fixed list of the API: type of donation (1 Amount, 2 In Kind Gifts). The type of sponsorship is a row of the Sponsorship Types list. */
export const SPONSOR_CODES = Object.freeze({
  amount: '1',
  inKind: '2',
} as const)

/** The logo rules of the API (`Sponsor/UploadSponsorLogo`): PNG, JPEG or GIF, at most 1 MB, a declared name of at most 100 characters. */
export const SPONSOR_FILE_LIMITS = Object.freeze({
  logoMaxSizeMb: 1,
  maxFileNameLength: 100,
  extensions: ['png', 'jpg', 'jpeg', 'gif'],
} as const)

/** The texts of the form rules: the same as the API validator. */
export const SPONSOR_MESSAGES = Object.freeze({
  nameRequired: 'Sponsor name is required.',
  nameTooLong: 'Sponsor name must be at most 100 characters.',
  nameInvalid: 'Sponsor Name Cannot Contain The Characters < Or >.',
  sponsorshipTypeInvalid: 'Select a valid type of sponsorship.',
  donationTypeInvalid: 'Type of donation must be amount or in kind gifts.',
  amountRequired: 'Donation amount is required.',
  amountRange: 'Donation amount must be greater than 0 and at most 9,999,999.99.',
  itemNameRequired: 'Item name is required for in kind gifts.',
  itemNameTooLong: 'Item name must be at most 150 characters.',
  itemCountRequired: 'Item count is required.',
  itemCountRange: 'Item count must be between 1 and 99,999,999.',
  logoType: 'Only PNG, JPEG or GIF images are allowed.',
  logoSize: 'The logo must be at most 1 MB.',
  fileNameTooLong: 'The file name must be at most 100 characters.',
} as const)

/**
 * Form rules of the sponsor form, a preview of the API validator with the same texts: the name, the two types, and the amount (type of
 * donation Amount) or the item name and count (In Kind Gifts); the fields of the other type are not checked (the API ignores them).
 */
export const sponsorSchema = z
  .object({
    name: z
      .string()
      .trim()
      .min(1, SPONSOR_MESSAGES.nameRequired)
      .max(SPONSOR_FIELD_LIMITS.name, SPONSOR_MESSAGES.nameTooLong)
      .refine((value) => !/[<>]/.test(value), SPONSOR_MESSAGES.nameInvalid),
    sponsorshipType: z.string().refine((value) => /^[1-9]\d*$/.test(value), SPONSOR_MESSAGES.sponsorshipTypeInvalid),
    donationType: z.string().refine((value) => value === SPONSOR_CODES.amount || value === SPONSOR_CODES.inKind, SPONSOR_MESSAGES.donationTypeInvalid),
    amount: z.number().optional(),
    itemName: z.string(),
    itemCount: z.number().optional(),
  })
  .superRefine((v, ctx) => {
    if (v.donationType === SPONSOR_CODES.amount) {
      if (v.amount === undefined) ctx.addIssue({ code: 'custom', path: ['amount'], message: SPONSOR_MESSAGES.amountRequired })
      else if (v.amount <= SPONSOR_FIELD_LIMITS.amountMin || v.amount > SPONSOR_FIELD_LIMITS.amountMax) ctx.addIssue({ code: 'custom', path: ['amount'], message: SPONSOR_MESSAGES.amountRange })
      return
    }
    const itemName = v.itemName.trim()
    if (itemName === '') ctx.addIssue({ code: 'custom', path: ['itemName'], message: SPONSOR_MESSAGES.itemNameRequired })
    else if (itemName.length > SPONSOR_FIELD_LIMITS.itemName) ctx.addIssue({ code: 'custom', path: ['itemName'], message: SPONSOR_MESSAGES.itemNameTooLong })
    const count = v.itemCount
    if (count === undefined) ctx.addIssue({ code: 'custom', path: ['itemCount'], message: SPONSOR_MESSAGES.itemCountRequired })
    else if (!Number.isInteger(count) || count < SPONSOR_FIELD_LIMITS.itemCountMin || count > SPONSOR_FIELD_LIMITS.itemCountMax) {
      ctx.addIssue({ code: 'custom', path: ['itemCount'], message: SPONSOR_MESSAGES.itemCountRange })
    }
  })

/** The extension of a file name in lower case, without the dot (`''` when there is none). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with a sponsor logo file (type, size, name length), or `undefined` when it is acceptable. The upload control uses the same limits. */
export const validateSponsorLogo = (file: File): string | undefined => {
  const allowed: readonly string[] = SPONSOR_FILE_LIMITS.extensions
  if (!allowed.includes(extensionOf(file.name))) return SPONSOR_MESSAGES.logoType
  if (file.size > megabytesToBytes(SPONSOR_FILE_LIMITS.logoMaxSizeMb)) return SPONSOR_MESSAGES.logoSize
  if (file.name.length > SPONSOR_FILE_LIMITS.maxFileNameLength) return SPONSOR_MESSAGES.fileNameTooLong
  return undefined
}
