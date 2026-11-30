import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'
import { megabytesToBytes } from '@app/utilities/fileSize'

/** The column sizes of dbo.Parish and the rules of the API validators (`ParishPlaceLimits`, `ParishPlaceBaseDTOValidator`, `ParishProfileUpdateDTOValidator`); the API is authoritative. */
export const PARISH_PROFILE_FIELD_LIMITS = Object.freeze({ name: 250, patron: 250, address: 255, city: 100, zip: 10, phone: 20, phoneMinDigits: 10, email: 255, website: 255, landmark: 255 } as const)

/** The logo rules of the API: PNG or JPEG, at most 1 MB (the API checks the content of the file as well). */
export const PARISH_PROFILE_FILE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'] } as const)

/** The United States is country 1 in the API; its zip code is `12345` or `12345-6789` (other countries: free text). */
export const PARISH_PROFILE_UNITED_STATES_ID = '1'

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const PARISH_PROFILE_MESSAGES = Object.freeze({
  nameRequired: 'Name Is Required.',
  nameTooLong: 'Name Must Be 250 Characters Or Fewer.',
  patronRequired: 'Patron Is Required.',
  patronTooLong: 'Patron Must Be 250 Characters Or Fewer.',
  startDateRequired: 'Start Date Is Required.',
  startDateInFuture: 'Start Date Cannot Be In The Future.',
  establishmentDateRequired: 'Establishment Date Is Required.',
  establishmentDateInFuture: 'Establishment Date Cannot Be In The Future.',
  establishmentBeforeStart: 'Establishment Date Cannot Be Before The Start Date.',
  address1Required: 'Address Line 1 Is Required.',
  addressTooLong: 'An Address Line Must Be 255 Characters Or Fewer.',
  cityRequired: 'City Is Required.',
  cityTooLong: 'City Must Be 100 Characters Or Fewer.',
  countryRequired: 'Country Is Required.',
  stateRequired: 'State Is Required For The Selected Country.',
  zipRequired: 'Zip Code Is Required.',
  zipTooLong: 'Zip Code Must Be 10 Characters Or Fewer.',
  zipInvalidUnitedStates: 'Zip Code Must Be 5 Digits Or In The Format Of ZIP+4.',
  mobileRequired: 'Mobile Number Is Required.',
  mobileInvalid: 'Enter A Valid Mobile Number With At Least 10 Digits.',
  landlineInvalid: 'Enter A Valid Phone Number With At Least 10 Digits.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email Address.',
  websiteInvalid: 'Enter A Valid Website Address Starting With http:// Or https://.',
  landmarkTooLong: 'Landmark Must Be 255 Characters Or Fewer.',
  clergyDuplicate: 'A Priest Can Be Chosen Only Once.',
  parishPriestInClergy: 'The Parish Priest Cannot Also Be A Pastor, Associate Pastor Or Assistant Pastor.',
  logoType: 'Logo Must Be A PNG Or JPEG Image.',
  logoSize: 'Logo Must Be 1 MB Or Smaller.',
} as const)

const PHONE_PATTERN = /^[0-9+()\-.\s]+$/
const UNITED_STATES_ZIP = /^\d{5}(-\d{4})?$/

/** The extension of a file name in lower case, without the dot (`''` when there is none). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with a logo file (wrong type, or larger than the limit), or `undefined` when it is acceptable. The upload control and the schema use the same limits. */
export const validateParishLogo = (file: File): string | undefined => {
  const allowed: readonly string[] = PARISH_PROFILE_FILE_LIMITS.extensions
  if (!allowed.includes(extensionOf(file.name))) return PARISH_PROFILE_MESSAGES.logoType
  if (file.size > megabytesToBytes(PARISH_PROFILE_FILE_LIMITS.maxSizeMb)) return PARISH_PROFILE_MESSAGES.logoSize
  return undefined
}

const digitsOf = (text: string): number => text.replace(/\D/g, '').length
const validPhone = (value: string): boolean => value.length <= PARISH_PROFILE_FIELD_LIMITS.phone && PHONE_PATTERN.test(value) && digitsOf(value) >= PARISH_PROFILE_FIELD_LIMITS.phoneMinDigits

const isHttpUrl = (value: string): boolean => {
  try {
    const url = new URL(value)
    return url.protocol === 'http:' || url.protocol === 'https:'
  } catch {
    return false
  }
}

/**
 * The schema of the parish edit form: a preview of the API validator with the same texts. `stateRequired(countryId)` says whether the chosen country
 * has states (from the options the API sent). The server checks everything again, and also that the e-mail is free, the vicariate belongs to the
 * diocese, the parish priest and clergy are valid priests of the diocese (the parish priest and the pastors serving no other parish), and the logo by its content.
 */
export const parishProfileSchema = (stateRequired: (countryId: string) => boolean) =>
  z
    .object({
      name: z.string().trim().min(1, PARISH_PROFILE_MESSAGES.nameRequired).max(PARISH_PROFILE_FIELD_LIMITS.name, PARISH_PROFILE_MESSAGES.nameTooLong),
      patron: z.string().trim().min(1, PARISH_PROFILE_MESSAGES.patronRequired).max(PARISH_PROFILE_FIELD_LIMITS.patron, PARISH_PROFILE_MESSAGES.patronTooLong),
      startedOn: z.string().min(1, PARISH_PROFILE_MESSAGES.startDateRequired),
      establishedOn: z.string().min(1, PARISH_PROFILE_MESSAGES.establishmentDateRequired),
      addressLine1: z.string().trim().min(1, PARISH_PROFILE_MESSAGES.address1Required).max(PARISH_PROFILE_FIELD_LIMITS.address, PARISH_PROFILE_MESSAGES.addressTooLong),
      addressLine2: z.string().trim().max(PARISH_PROFILE_FIELD_LIMITS.address, PARISH_PROFILE_MESSAGES.addressTooLong),
      city: z.string().trim().min(1, PARISH_PROFILE_MESSAGES.cityRequired).max(PARISH_PROFILE_FIELD_LIMITS.city, PARISH_PROFILE_MESSAGES.cityTooLong),
      countryId: z.string().min(1, PARISH_PROFILE_MESSAGES.countryRequired),
      stateId: z.string(),
      zipCode: z.string().trim().min(1, PARISH_PROFILE_MESSAGES.zipRequired).max(PARISH_PROFILE_FIELD_LIMITS.zip, PARISH_PROFILE_MESSAGES.zipTooLong),
      mobile: z.string().trim().min(1, PARISH_PROFILE_MESSAGES.mobileRequired).refine(validPhone, PARISH_PROFILE_MESSAGES.mobileInvalid),
      landline: z.string().trim().refine((value) => value === '' || validPhone(value), PARISH_PROFILE_MESSAGES.landlineInvalid),
      email: z.string().trim().min(1, PARISH_PROFILE_MESSAGES.emailRequired).max(PARISH_PROFILE_FIELD_LIMITS.email, PARISH_PROFILE_MESSAGES.emailInvalid).pipe(z.email(PARISH_PROFILE_MESSAGES.emailInvalid)),
      website: z.string().trim().refine((value) => value === '' || (value.length <= PARISH_PROFILE_FIELD_LIMITS.website && isHttpUrl(value)), PARISH_PROFILE_MESSAGES.websiteInvalid),
      landmark: z.string().trim().max(PARISH_PROFILE_FIELD_LIMITS.landmark, PARISH_PROFILE_MESSAGES.landmarkTooLong),
      history: z.string(),
      notes: z.string(),
      vicariateId: z.string(),
      pastorId: z.string(),
      pastorIds: z.array(z.string()),
      associatePastorIds: z.array(z.string()),
      assistantPastorIds: z.array(z.string()),
      logo: z.array(z.instanceof(File)).max(1),
      removeLogo: z.boolean(),
    })
    .superRefine((v, ctx) => {
      if (isFutureIsoDate(v.startedOn)) ctx.addIssue({ code: 'custom', path: ['startedOn'], message: PARISH_PROFILE_MESSAGES.startDateInFuture })
      if (isFutureIsoDate(v.establishedOn)) ctx.addIssue({ code: 'custom', path: ['establishedOn'], message: PARISH_PROFILE_MESSAGES.establishmentDateInFuture })
      else if (v.startedOn !== '' && v.establishedOn !== '' && v.establishedOn < v.startedOn) ctx.addIssue({ code: 'custom', path: ['establishedOn'], message: PARISH_PROFILE_MESSAGES.establishmentBeforeStart })
      if (v.countryId !== '' && stateRequired(v.countryId) && v.stateId === '') ctx.addIssue({ code: 'custom', path: ['stateId'], message: PARISH_PROFILE_MESSAGES.stateRequired })
      if (v.countryId === PARISH_PROFILE_UNITED_STATES_ID && v.zipCode.trim() !== '' && !UNITED_STATES_ZIP.test(v.zipCode.trim())) ctx.addIssue({ code: 'custom', path: ['zipCode'], message: PARISH_PROFILE_MESSAGES.zipInvalidUnitedStates })
      const chosen = [...v.pastorIds, ...v.associatePastorIds, ...v.assistantPastorIds]
      if (v.pastorId !== '' && chosen.includes(v.pastorId)) ctx.addIssue({ code: 'custom', path: ['pastorIds'], message: PARISH_PROFILE_MESSAGES.parishPriestInClergy })
      if (new Set(chosen).size !== chosen.length) ctx.addIssue({ code: 'custom', path: ['assistantPastorIds'], message: PARISH_PROFILE_MESSAGES.clergyDuplicate })
      const logoProblem = v.logo[0] ? validateParishLogo(v.logo[0]) : undefined
      if (logoProblem) ctx.addIssue({ code: 'custom', path: ['logo'], message: logoProblem })
    })
