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

/** The codes of the two fixed lists of the API: type of sponsorship (1 Title Sponsor, 2 Associate Sponsor) and type of donation (1 Amount, 2 In Kind Gifts). */
export const SPONSOR_CODES = Object.freeze({
  titleSponsor: '1',
  associateSponsor: '2',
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
  nameRequired: 'Sponsor Name Is Required.',
  nameTooLong: 'Sponsor Name Must Be At Most 100 Characters.',
  nameInvalid: 'Sponsor Name Cannot Contain The Characters < Or >.',
  sponsorshipTypeInvalid: 'Type Of Sponsorship Must Be Title Sponsor Or Associate Sponsor.',
  donationTypeInvalid: 'Type Of Donation Must Be Amount Or In Kind Gifts.',
  amountRequired: 'Donation Amount Is Required.',
  amountRange: 'Donation Amount Must Be Greater Than 0 And At Most 9,999,999.99.',
  itemNameRequired: 'Item Name Is Required For In Kind Gifts.',
  itemNameTooLong: 'Item Name Must Be At Most 150 Characters.',
  itemCountRequired: 'Item Count Is Required.',
  itemCountRange: 'Item Count Must Be Between 1 And 99,999,999.',
  logoType: 'Only PNG, JPEG Or GIF Images Are Allowed.',
  logoSize: 'The Logo Must Be At Most 1 MB.',
  fileNameTooLong: 'The File Name Must Be At Most 100 Characters.',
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
    sponsorshipType: z.string().refine((value) => value === SPONSOR_CODES.titleSponsor || value === SPONSOR_CODES.associateSponsor, SPONSOR_MESSAGES.sponsorshipTypeInvalid),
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
