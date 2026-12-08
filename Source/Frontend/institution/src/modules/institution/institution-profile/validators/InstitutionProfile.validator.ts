import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'

/** The column sizes of dbo.Institution (`InstitutionProfileLimits`, `InstitutionDTOValidator` of the Institution API); the API validator is authoritative. */
export const INSTITUTION_PROFILE_FIELD_LIMITS = Object.freeze({ address: 255, city: 100, zip: 10, phone: 20, email: 255, website: 255, motto: 250, statement: 1000 } as const)

/** The logo rules of the API: PNG or JPEG, at most 1 MB (the API checks the first bytes of the file as well). */
export const INSTITUTION_PROFILE_FILE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'] } as const)

/** The United States is country 1 in the API; its zip code is `12345` or `12345-6789`. */
export const INSTITUTION_PROFILE_UNITED_STATES_ID = '1'

/** The texts of the form rules (the same as `InstitutionProfileMessages` of the API). */
export const INSTITUTION_PROFILE_MESSAGES = Object.freeze({
  addressTooLong: 'Address Must Be At Most 255 Characters.',
  cityTooLong: 'City Must Be At Most 100 Characters.',
  stateRequired: 'State Is Required For This Country.',
  countryRequiredForState: 'Select The Country Of The State.',
  zipTooLong: 'Zip Code Must Be At Most 10 Characters.',
  zipInvalid: 'Enter A Valid Zip Code (12345 Or 12345-6789).',
  phoneInvalid: 'Enter A Valid Phone Number Of At Least 10 Digits.',
  emailInvalid: 'Enter A Valid Email Address.',
  websiteInvalid: 'Enter A Valid Website Starting With http:// Or https://.',
  mottoTooLong: 'Motto Must Be At Most 250 Characters.',
  visionTooLong: 'Vision Must Be At Most 1000 Characters.',
  missionTooLong: 'Mission Must Be At Most 1000 Characters.',
  logoType: 'Logo Must Be A PNG Or JPEG Image.',
  logoSize: 'Logo Must Be At Most 1 MB.',
} as const)

const PHONE_PATTERN = /^[0-9+()\-.\s]+$/
const PHONE_MIN_DIGITS = 10
const ZIP_PATTERN = /^\d{5}(-\d{4})?$/

/** The extension of a file name in lower case, without the dot (`''` when there is none). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with a logo file (wrong type, or larger than the limit), or `undefined` when it is acceptable. The upload control and the schema use the same limits. */
export const validateInstitutionLogo = (file: File): string | undefined => {
  const allowed: readonly string[] = INSTITUTION_PROFILE_FILE_LIMITS.extensions
  if (!allowed.includes(extensionOf(file.name))) return INSTITUTION_PROFILE_MESSAGES.logoType
  if (file.size > megabytesToBytes(INSTITUTION_PROFILE_FILE_LIMITS.maxSizeMb)) return INSTITUTION_PROFILE_MESSAGES.logoSize
  return undefined
}

const isHttpUrl = (value: string): boolean => {
  try {
    const url = new URL(value)
    return url.protocol === 'http:' || url.protocol === 'https:'
  } catch {
    return false
  }
}

const isPhone = (value: string): boolean => PHONE_PATTERN.test(value) && value.replace(/\D/g, '').length >= PHONE_MIN_DIGITS

/**
 * The schema of the Institution Profile form: a preview of the API validator with the same texts. Every field is optional; `stateRequired(countryId)` says whether the
 * chosen country has states (from the lists of the API). The server checks everything again, and also the country, the state and the logo by its content.
 */
export const institutionProfileSchema = (stateRequired: (countryId: string) => boolean) =>
  z
    .object({
      addressLine1: z.string().trim().max(INSTITUTION_PROFILE_FIELD_LIMITS.address, INSTITUTION_PROFILE_MESSAGES.addressTooLong),
      addressLine2: z.string().trim().max(INSTITUTION_PROFILE_FIELD_LIMITS.address, INSTITUTION_PROFILE_MESSAGES.addressTooLong),
      city: z.string().trim().max(INSTITUTION_PROFILE_FIELD_LIMITS.city, INSTITUTION_PROFILE_MESSAGES.cityTooLong),
      countryId: z.string(),
      stateId: z.string(),
      zipCode: z.string().trim().max(INSTITUTION_PROFILE_FIELD_LIMITS.zip, INSTITUTION_PROFILE_MESSAGES.zipTooLong),
      phone: z.string().trim().refine((value) => value === '' || (value.length <= INSTITUTION_PROFILE_FIELD_LIMITS.phone && isPhone(value)), INSTITUTION_PROFILE_MESSAGES.phoneInvalid),
      email: z.string().trim().refine((value) => value === '' || (value.length <= INSTITUTION_PROFILE_FIELD_LIMITS.email && z.email().safeParse(value).success), INSTITUTION_PROFILE_MESSAGES.emailInvalid),
      website: z.string().trim().refine((value) => value === '' || (value.length <= INSTITUTION_PROFILE_FIELD_LIMITS.website && isHttpUrl(value)), INSTITUTION_PROFILE_MESSAGES.websiteInvalid),
      motto: z.string().trim().max(INSTITUTION_PROFILE_FIELD_LIMITS.motto, INSTITUTION_PROFILE_MESSAGES.mottoTooLong),
      vision: z.string().trim().max(INSTITUTION_PROFILE_FIELD_LIMITS.statement, INSTITUTION_PROFILE_MESSAGES.visionTooLong),
      mission: z.string().trim().max(INSTITUTION_PROFILE_FIELD_LIMITS.statement, INSTITUTION_PROFILE_MESSAGES.missionTooLong),
      logo: z.array(z.instanceof(File)).max(1),
      removeLogo: z.boolean(),
    })
    .superRefine((v, ctx) => {
      if (v.stateId !== '' && v.countryId === '') ctx.addIssue({ code: 'custom', path: ['countryId'], message: INSTITUTION_PROFILE_MESSAGES.countryRequiredForState })
      if (v.countryId !== '' && stateRequired(v.countryId) && v.stateId === '') ctx.addIssue({ code: 'custom', path: ['stateId'], message: INSTITUTION_PROFILE_MESSAGES.stateRequired })
      if (v.countryId === INSTITUTION_PROFILE_UNITED_STATES_ID && v.zipCode.trim() !== '' && !ZIP_PATTERN.test(v.zipCode.trim())) ctx.addIssue({ code: 'custom', path: ['zipCode'], message: INSTITUTION_PROFILE_MESSAGES.zipInvalid })
      const logoProblem = v.logo[0] ? validateInstitutionLogo(v.logo[0]) : undefined
      if (logoProblem) ctx.addIssue({ code: 'custom', path: ['logo'], message: logoProblem })
    })
