import { z } from 'zod'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { megabytesToBytes } from '@app/utilities/fileSize'

/*
 * Form rules of the congregation master and its provinces: a preview of the API validators (`CongregationDTOValidator`,
 * `CongregationProvinceDTOValidator`, with the limits of the dbo.Congregation and dbo.CongregationProvince columns) that shows the same
 * texts. The server stays authoritative: it also checks that the name is free in the type, that the home diocese and the country exist,
 * that the state belongs to the country, and it checks the logo by its content.
 */

/** Column sizes of dbo.Congregation (script 142); the API validator is authoritative. */
export const CONGREGATION_FIELD_LIMITS = Object.freeze({
  name: 250,
  abbreviation: 20,
  founder: 150,
  foundedYearMin: 1000,
  foundedYearLength: 4,
  charism: 1000,
  feastDay: 100,
  address: 255,
  city: 100,
  website: 255,
} as const)

/** Column sizes of dbo.CongregationProvince (script 142) and the phone rule of the API validator. */
export const PROVINCE_FIELD_LIMITS = Object.freeze({
  name: 150,
  address: 255,
  city: 100,
  zip: 10,
  provincialSuperior: 150,
  email: 255,
  phone: 20,
  phoneMinDigits: 10,
  website: 255,
} as const)

/** The logo rules of the API (`CongregationLogoDTOValidator`): PNG or JPEG, at most 1 MB. */
export const CONGREGATION_FILE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'] } as const)

/** The values the type, right and form selects may hold (the API's stored values). */
const TYPE_VALUES: readonly string[] = ['1', '2']
const RIGHT_VALUES: readonly string[] = ['1', '2']
const FORM_VALUES: readonly string[] = ['1', '2']
const CLERICAL_VALUES: readonly string[] = ['true', 'false']
/** The type value of a men's congregation and the right value of a diocesan one. */
export const CONGREGATION_MEN = '1'
export const CONGREGATION_DIOCESAN = '2'
const YEAR_PATTERN = /^\d{4}$/
/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/
const ZIP_PATTERN = /^\d{5}(-\d{4})?$/

/** The texts of the form rules: Title Case sentences that name the field (the same words as the API validator). */
export const CONGREGATION_MESSAGES = Object.freeze({
  typeRequired: 'Type Is Required.',
  nameRequired: 'Congregation Name Is Required.',
  nameTooLong: 'Congregation Name Must Be At Most 250 Characters.',
  abbreviationTooLong: 'Abbreviation Must Be At Most 20 Characters.',
  rightRequired: 'Canonical Right Is Required.',
  formRequired: 'Form Is Required.',
  clericalRequired: "Clerical Or Lay Is Required For A Men's Congregation.",
  homeDioceseRequired: 'Home Diocese Is Required For A Congregation Of Diocesan Right.',
  founderTooLong: 'Founder Must Be At Most 150 Characters.',
  foundedPlaceTooLong: 'Founded Place Must Be At Most 150 Characters.',
  foundedYearInvalid: 'Founded Year Must Be Between 1000 And The Current Year.',
  charismTooLong: 'Charism Must Be At Most 1000 Characters.',
  feastDayTooLong: 'Feast Day Must Be At Most 100 Characters.',
  generalateAddressTooLong: 'Generalate Address Must Be At Most 255 Characters.',
  generalateCityTooLong: 'Generalate City Must Be At Most 100 Characters.',
  websiteInvalid: 'Enter A Valid Website Address Starting With Http Or Https.',
  logoType: 'Logo Must Be A PNG Or JPEG Image.',
  logoSize: 'Logo Must Be 1 MB Or Smaller.',
  logoCount: 'Only One Logo Can Be Uploaded.',
  provinceNameRequired: 'Province Name Is Required.',
  provinceNameTooLong: 'Province Name Must Be At Most 150 Characters.',
  address1TooLong: 'Address Line 1 Is Too Long.',
  address2TooLong: 'Address Line 2 Is Too Long.',
  cityTooLong: 'City Is Too Long.',
  zipTooLong: 'Zip Code Is Too Long.',
  zipInvalid: 'Enter A Valid Zip Code.',
  stateCountryRequired: 'Country Is Required For A State.',
  provincialSuperiorTooLong: 'Provincial Superior Must Be At Most 150 Characters.',
  emailTooLong: 'Email Is Too Long.',
  emailInvalid: 'Enter A Valid Email Address.',
  phoneInvalid: 'Enter A Phone Number As (999) 999-9999.',
} as const)

/** The extension of a file name in lower case, without the dot (`''` when there is none). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with a logo file (wrong type, or larger than the limit), or `undefined` when it is acceptable. */
export const validateCongregationLogo = (file: File): string | undefined => {
  const allowed: readonly string[] = CONGREGATION_FILE_LIMITS.extensions
  if (!allowed.includes(extensionOf(file.name))) return CONGREGATION_MESSAGES.logoType
  if (file.size > megabytesToBytes(CONGREGATION_FILE_LIMITS.maxSizeMb)) return CONGREGATION_MESSAGES.logoSize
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

/** A founding year typed as four digits between 1000 and the current year (compared as text, both are four digits). */
const isFoundedYear = (value: string): boolean => YEAR_PATTERN.test(value) && value >= String(CONGREGATION_FIELD_LIMITS.foundedYearMin) && value <= todayIsoDate().slice(0, CONGREGATION_FIELD_LIMITS.foundedYearLength)

const optionalText = (max: number, tooLong: string) => z.string().trim().max(max, tooLong)
const optionalWebsite = (max: number) => z.string().trim().refine((value) => value === '' || (value.length <= max && isHttpUrl(value)), CONGREGATION_MESSAGES.websiteInvalid)

/** The schema of the congregation form: Clerical or Lay only for men, the home diocese only for a congregation of diocesan right. */
export const congregationSchema = z
  .object({
    congregationType: z.string().refine((value) => TYPE_VALUES.includes(value), CONGREGATION_MESSAGES.typeRequired),
    name: z.string().trim().min(1, CONGREGATION_MESSAGES.nameRequired).max(CONGREGATION_FIELD_LIMITS.name, CONGREGATION_MESSAGES.nameTooLong),
    abbreviation: optionalText(CONGREGATION_FIELD_LIMITS.abbreviation, CONGREGATION_MESSAGES.abbreviationTooLong),
    canonicalRight: z.string().refine((value) => RIGHT_VALUES.includes(value), CONGREGATION_MESSAGES.rightRequired),
    instituteForm: z.string().refine((value) => FORM_VALUES.includes(value), CONGREGATION_MESSAGES.formRequired),
    isClerical: z.string(),
    homeDioceseId: z.string(),
    founder: optionalText(CONGREGATION_FIELD_LIMITS.founder, CONGREGATION_MESSAGES.founderTooLong),
    foundedPlace: optionalText(CONGREGATION_FIELD_LIMITS.founder, CONGREGATION_MESSAGES.foundedPlaceTooLong),
    foundedYear: z.string().trim().refine((value) => value === '' || isFoundedYear(value), CONGREGATION_MESSAGES.foundedYearInvalid),
    charism: optionalText(CONGREGATION_FIELD_LIMITS.charism, CONGREGATION_MESSAGES.charismTooLong),
    feastDay: optionalText(CONGREGATION_FIELD_LIMITS.feastDay, CONGREGATION_MESSAGES.feastDayTooLong),
    generalateAddress: optionalText(CONGREGATION_FIELD_LIMITS.address, CONGREGATION_MESSAGES.generalateAddressTooLong),
    generalateCity: optionalText(CONGREGATION_FIELD_LIMITS.city, CONGREGATION_MESSAGES.generalateCityTooLong),
    generalateCountryId: z.string(),
    website: optionalWebsite(CONGREGATION_FIELD_LIMITS.website),
    isActive: z.boolean(),
    logo: z.array(z.instanceof(File)),
    removeLogo: z.boolean(),
  })
  .superRefine((v, ctx) => {
    if (v.congregationType === CONGREGATION_MEN && !CLERICAL_VALUES.includes(v.isClerical)) ctx.addIssue({ code: 'custom', path: ['isClerical'], message: CONGREGATION_MESSAGES.clericalRequired })
    if (v.canonicalRight === CONGREGATION_DIOCESAN && v.homeDioceseId === '') ctx.addIssue({ code: 'custom', path: ['homeDioceseId'], message: CONGREGATION_MESSAGES.homeDioceseRequired })
    if (v.logo.length > 1) ctx.addIssue({ code: 'custom', path: ['logo'], message: CONGREGATION_MESSAGES.logoCount })
    const logoProblem = v.logo[0] ? validateCongregationLogo(v.logo[0]) : undefined
    if (logoProblem) ctx.addIssue({ code: 'custom', path: ['logo'], message: logoProblem })
  })

/** The schema of the province form: only the name is required; a state needs its country. */
export const provinceSchema = z
  .object({
    name: z.string().trim().min(1, CONGREGATION_MESSAGES.provinceNameRequired).max(PROVINCE_FIELD_LIMITS.name, CONGREGATION_MESSAGES.provinceNameTooLong),
    addressLine1: optionalText(PROVINCE_FIELD_LIMITS.address, CONGREGATION_MESSAGES.address1TooLong),
    addressLine2: optionalText(PROVINCE_FIELD_LIMITS.address, CONGREGATION_MESSAGES.address2TooLong),
    city: optionalText(PROVINCE_FIELD_LIMITS.city, CONGREGATION_MESSAGES.cityTooLong),
    countryId: z.string(),
    stateId: z.string(),
    zipCode: optionalText(PROVINCE_FIELD_LIMITS.zip, CONGREGATION_MESSAGES.zipTooLong).refine((value) => value === '' || ZIP_PATTERN.test(value), CONGREGATION_MESSAGES.zipInvalid),
    provincialSuperior: optionalText(PROVINCE_FIELD_LIMITS.provincialSuperior, CONGREGATION_MESSAGES.provincialSuperiorTooLong),
    email: z.string().trim().max(PROVINCE_FIELD_LIMITS.email, CONGREGATION_MESSAGES.emailTooLong).refine((value) => value === '' || z.email().safeParse(value).success, CONGREGATION_MESSAGES.emailInvalid),
    phone: z.string().trim().refine((value) => value === '' || PHONE_PATTERN.test(value), CONGREGATION_MESSAGES.phoneInvalid),
    website: optionalWebsite(PROVINCE_FIELD_LIMITS.website),
    isActive: z.boolean(),
  })
  .superRefine((v, ctx) => {
    if (v.stateId !== '' && v.countryId === '') ctx.addIssue({ code: 'custom', path: ['countryId'], message: CONGREGATION_MESSAGES.stateCountryRequired })
  })
