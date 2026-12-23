import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'
import { joinedOnError } from './LeadershipHistory.validator'
import { containsHtmlTag, isCityName, isNameText, isPossibleZipCode, isUsPhoneNumber, isWebsiteAddress } from '@app/utilities/textRules'

/*
 * Form rules of the diocese details screen: a preview of the API validator (`DioceseDTOValidator`, authoritative) with the same limits
 * (the dbo.Diocese column sizes) and the legacy formats (zip code, at least 10 digits for a phone, digits only for a fax).
 */

/** Column sizes of dbo.Diocese and the phone, fax and zip rules of the API validator. */
export const DIOCESE_FIELD_LIMITS = Object.freeze({
  name: 250,
  motto: 255,
  address: 255,
  city: 50,
  zip: 10,
  email: 255,
  phone: 20,
  fax: 15,
  website: 255,
  /** The most text characters of the rich text editors (tags not counted). The columns are nvarchar(max), so this is a limit of the form only. */
  history: 1000,
  notes: 1000,
} as const)

/** The texts of the form rules: sentence-case sentences that name the field. */
export const DIOCESE_MESSAGES = Object.freeze({
  nameRequired: 'Diocese name is required.',
  nameTooLong: 'Diocese name is too long.',
  mottoTooLong: 'Motto is too long.',
  bishopRequired: 'Bishop is required.',
  bishopSecretaryRequired: "Bishop's secretary is required.",
  vicarGeneralRequired: 'Vicar general is required.',
  administratorRequired: 'Administrator is required.',
  startedOnRequired: 'Start date is required.',
  startedOnFuture: 'Start date cannot be in the future.',
  establishedOnRequired: 'Establishment date is required.',
  establishedOnFuture: 'Establishment date cannot be in the future.',
  establishedOnBeforeStart: 'Establishment date cannot be before the start date.',
  addressLine1Required: 'Address line 1 is required.',
  addressLineTooLong: 'An address line is too long.',
  cityRequired: 'City is required.',
  cityTooLong: 'City is too long.',
  countryRequired: 'Country is required.',
  stateRequired: 'State is required.',
  zipRequired: 'Zip code is required.',
  zipInvalid: 'Enter a valid zip code.',
  zipImpossible: 'Enter a valid zip code, for example 45202.',
  emailRequired: 'Email is required.',
  emailInvalid: 'Enter a valid email address.',
  mobileRequired: 'Mobile number is required.',
  mobileInvalid: 'Enter a valid mobile number, for example (202) 555-0123.',
  nameInvalid: 'Diocese name must start with a letter and contain only letters, spaces, periods, apostrophes and hyphens.',
  mottoHtml: 'Motto must not contain HTML tags.',
  addressLineHtml: 'An address line must not contain HTML tags.',
  cityInvalid: 'City must start with a letter and contain only letters, spaces, periods, apostrophes and hyphens.',
  phoneInvalid: 'Enter a phone number as (999) 999-9999.',
  landlineCodeInvalid: 'Select a valid landline country code.',
  landlineUsInvalid: 'Enter a valid US landline number, for example (202) 555-0123.',
  landlineInternationalInvalid: 'Enter a valid landline number with 4 to 14 digits.',
  faxInvalid: 'Enter a fax number as (999) 999-9999.',
  websiteInvalid: 'Enter a full website address, for example https://www.example.org.',
} as const)

/** The country calling code a landline gets when none is chosen: the United States (+1). */
export const LANDLINE_DEFAULT_COUNTRY_CODE = '+1'

/** The calling codes the landline offers (the label is shown, the code is saved); the United States first. A code outside this list is not offered, but a saved one is still shown. */
export const LANDLINE_COUNTRY_CODES = Object.freeze([
  { value: '+1', label: '+1' },
  { value: '+44', label: '+44' },
  { value: '+61', label: '+61' },
  { value: '+91', label: '+91' },
  { value: '+353', label: '+353' },
  { value: '+49', label: '+49' },
  { value: '+33', label: '+33' },
  { value: '+39', label: '+39' },
  { value: '+34', label: '+34' },
  { value: '+52', label: '+52' },
  { value: '+63', label: '+63' },
  { value: '+234', label: '+234' },
  { value: '+254', label: '+254' },
  { value: '+27', label: '+27' },
] as const)

export const LANDLINE_CODE_PATTERN = /^\+[1-9]\d{0,3}$/
const LANDLINE_CHARACTERS = /^\+?[\d\s().-]+$/
const INTERNATIONAL_LANDLINE_DIGITS = /^\d{4,14}$/

/**
 * The message a landline breaks, or an empty text when it is fine (a preview of the API rule): empty is allowed; the code is a plus sign and one to four
 * digits; for +1 the number is a US number (formatting characters and a leading +1 or 1 are allowed); for another code it holds 4 to 14 digits.
 */
export const landlineError = (code: string, phone: string): string => {
  if (phone.trim() === '') return ''
  if (!LANDLINE_CODE_PATTERN.test(code)) return DIOCESE_MESSAGES.landlineCodeInvalid
  const digits = phone.replace(/\D/g, '')
  if (code === LANDLINE_DEFAULT_COUNTRY_CODE) {
    return isUsPhoneNumber(phone) ? '' : DIOCESE_MESSAGES.landlineUsInvalid
  }
  return LANDLINE_CHARACTERS.test(phone.trim()) && INTERNATIONAL_LANDLINE_DIGITS.test(digits) ? '' : DIOCESE_MESSAGES.landlineInternationalInvalid
}

const ZIP_PATTERN = /^\d{5}(-\d{4})?$/
/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/

const optionalText = (max: number, tooLong: string, htmlMessage: string) => z.string().trim().max(max, tooLong).refine((value) => !containsHtmlTag(value), htmlMessage)

/** A Start Date of an office whose holder changed: optional here (the form shows it only then), not in the future, not before 1500; the message is the one of the rule. */
const joinedOnText = z.string().superRefine((value, ctx) => {
  const message = joinedOnError(value)
  if (message !== '') ctx.addIssue({ code: 'custom', message })
})

/** The schema of the diocese details form (every field is text; `toInput` of the module turns it into the API body). */
export const dioceseSchema = z
  .object({
    code: z.string(),
    name: z.string().trim().min(1, DIOCESE_MESSAGES.nameRequired).max(DIOCESE_FIELD_LIMITS.name, DIOCESE_MESSAGES.nameTooLong).refine(isNameText, DIOCESE_MESSAGES.nameInvalid),
    motto: optionalText(DIOCESE_FIELD_LIMITS.motto, DIOCESE_MESSAGES.mottoTooLong, DIOCESE_MESSAGES.mottoHtml),
    bishopId: z.string().min(1, DIOCESE_MESSAGES.bishopRequired),
    bishopSecretaryId: z.string().min(1, DIOCESE_MESSAGES.bishopSecretaryRequired),
    vicarGeneralId: z.string().min(1, DIOCESE_MESSAGES.vicarGeneralRequired),
    administratorId: z.string().min(1, DIOCESE_MESSAGES.administratorRequired),
    bishopJoinedOn: joinedOnText,
    bishopSecretaryJoinedOn: joinedOnText,
    vicarGeneralJoinedOn: joinedOnText,
    administratorJoinedOn: joinedOnText,
    startedOn: z.string().min(1, DIOCESE_MESSAGES.startedOnRequired).refine((value) => !isFutureIsoDate(value), DIOCESE_MESSAGES.startedOnFuture),
    establishedOn: z.string().min(1, DIOCESE_MESSAGES.establishedOnRequired).refine((value) => !isFutureIsoDate(value), DIOCESE_MESSAGES.establishedOnFuture),
    addressLine1: z.string().trim().min(1, DIOCESE_MESSAGES.addressLine1Required).max(DIOCESE_FIELD_LIMITS.address, DIOCESE_MESSAGES.addressLineTooLong).refine((value) => !containsHtmlTag(value), DIOCESE_MESSAGES.addressLineHtml),
    addressLine2: optionalText(DIOCESE_FIELD_LIMITS.address, DIOCESE_MESSAGES.addressLineTooLong, DIOCESE_MESSAGES.addressLineHtml),
    city: z.string().trim().min(1, DIOCESE_MESSAGES.cityRequired).max(DIOCESE_FIELD_LIMITS.city, DIOCESE_MESSAGES.cityTooLong).refine(isCityName, DIOCESE_MESSAGES.cityInvalid),
    countryId: z.string().min(1, DIOCESE_MESSAGES.countryRequired),
    stateId: z.string().min(1, DIOCESE_MESSAGES.stateRequired),
    zipCode: z.string().trim().min(1, DIOCESE_MESSAGES.zipRequired).regex(ZIP_PATTERN, DIOCESE_MESSAGES.zipInvalid).refine(isPossibleZipCode, DIOCESE_MESSAGES.zipImpossible),
    email: z.string().trim().min(1, DIOCESE_MESSAGES.emailRequired).max(DIOCESE_FIELD_LIMITS.email, DIOCESE_MESSAGES.emailInvalid).pipe(z.email(DIOCESE_MESSAGES.emailInvalid)),
    mobile: z.string().trim().min(1, DIOCESE_MESSAGES.mobileRequired).max(DIOCESE_FIELD_LIMITS.phone, DIOCESE_MESSAGES.mobileInvalid).regex(PHONE_PATTERN, DIOCESE_MESSAGES.mobileInvalid).refine(isUsPhoneNumber, DIOCESE_MESSAGES.mobileInvalid),
    landlineCountryCode: z.string(),
    phone: z.string().trim().max(DIOCESE_FIELD_LIMITS.phone, DIOCESE_MESSAGES.landlineUsInvalid),
    fax: z.string().trim().max(DIOCESE_FIELD_LIMITS.phone, DIOCESE_MESSAGES.faxInvalid).refine((value) => value === '' || PHONE_PATTERN.test(value), DIOCESE_MESSAGES.faxInvalid).refine(isUsPhoneNumber, DIOCESE_MESSAGES.faxInvalid),
    website: z.string().trim().max(DIOCESE_FIELD_LIMITS.website, DIOCESE_MESSAGES.websiteInvalid).refine(isWebsiteAddress, DIOCESE_MESSAGES.websiteInvalid),
    history: z.string(),
    notes: z.string(),
  })
  .refine((v) => v.startedOn === '' || v.establishedOn === '' || v.establishedOn >= v.startedOn, { path: ['establishedOn'], message: DIOCESE_MESSAGES.establishedOnBeforeStart })
  .superRefine((v, ctx) => {
    const message = landlineError(v.landlineCountryCode, v.phone)
    if (message !== '') ctx.addIssue({ code: 'custom', path: [v.landlineCountryCode === '' || !LANDLINE_CODE_PATTERN.test(v.landlineCountryCode) ? 'landlineCountryCode' : 'phone'], message })
  })
