import { z } from 'zod'

/** Field sizes of the seminary record (`SetupLimits` of the Seminary API); the API validator is authoritative. */
export const SEMINARY_PROFILE_FIELD_LIMITS = Object.freeze({ name: 200, address: 200, city: 100, zip: 20, phone: 30, phoneMinDigits: 10, email: 256, website: 256, academicYear: 20 } as const)

/** The seminary type ids (Seminary.Seminary.SeminaryType) as the form holds them: 1 Minor, 2 Major, 3 Religious Seminary. */
export const SEMINARY_TYPE_IDS = Object.freeze({ minor: '1', major: '2', religious: '3' } as const)

const PHONE_PATTERN = /^[0-9+()\-.\s]+$/
const NON_DIGIT = /\D/g
/** The form of an e-mail address (the API's `EmailPattern`). */
const EMAIL_PATTERN = /^[A-Z0-9._%+'-]+@[A-Z0-9.-]+\.[A-Z]{2,}$/i
const WEBSITE_PATTERN = /^https?:\/\/[^\s.]+\.\S+$/
const ACADEMIC_YEAR_PATTERN = /^\d{4}-\d{4}$/

/** The id of the United States in dbo.Country: the zip code of that country is 5 digits or ZIP+4. */
export const SEMINARY_PROFILE_UNITED_STATES_COUNTRY_ID = '1'

/** The zip code of the United States: 5 digits, or 5 digits, a dash and 4 digits (ZIP+4). */
export const SEMINARY_PROFILE_US_ZIP_PATTERN = /^\d{5}(-\d{4})?$/

export const SEMINARY_PROFILE_MESSAGES = Object.freeze({
  nameRequired: 'Seminary Name Is Required.',
  typeRequired: 'Seminary Type Is Required.',
  stagesRequired: 'Choose At Least One Formation Stage Offered.',
  cityRequired: 'City Is Required.',
  phoneInvalid: `Enter A Valid Phone Number With At Least ${String(SEMINARY_PROFILE_FIELD_LIMITS.phoneMinDigits)} Digits.`,
  faxInvalid: `Enter A Valid Fax Number With At Least ${String(SEMINARY_PROFILE_FIELD_LIMITS.phoneMinDigits)} Digits.`,
  zipUnitedStates: 'Zip Code Must Be 5 Digits Or In The Format Of ZIP+4.',
  fieldTooLong: 'A Field Is Longer Than Allowed.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email Address.',
  websiteInvalid: 'Enter A Valid Website (https://...).',
  academicYearRequired: 'Current Academic Year Is Required.',
  academicYearInvalid: 'Enter The Academic Year As 2026-2027.',
  religiousOwner: 'A Religious Seminary Must Be Owned By A Congregation.',
} as const)

/** An optional phone or fax: when given, phone characters only and at least 10 digits. */
const optionalPhone = (invalid: string) => z.string().trim().max(SEMINARY_PROFILE_FIELD_LIMITS.phone, SEMINARY_PROFILE_MESSAGES.fieldTooLong)
  .refine((value) => value === '' || (PHONE_PATTERN.test(value) && value.replace(NON_DIGIT, '').length >= SEMINARY_PROFILE_FIELD_LIMITS.phoneMinDigits), invalid)

export const seminaryProfileSchema = z.object({
  name: z.string().trim().min(1, SEMINARY_PROFILE_MESSAGES.nameRequired).max(SEMINARY_PROFILE_FIELD_LIMITS.name),
  type: z.string().refine((value) => (Object.values(SEMINARY_TYPE_IDS) as string[]).includes(value), SEMINARY_PROFILE_MESSAGES.typeRequired),
  stagesOffered: z.array(z.string()),
  address: z.string().trim().max(SEMINARY_PROFILE_FIELD_LIMITS.address),
  city: z.string().trim().min(1, SEMINARY_PROFILE_MESSAGES.cityRequired).max(SEMINARY_PROFILE_FIELD_LIMITS.city),
  state: z.string(),
  country: z.string(),
  zipCode: z.string().trim().max(SEMINARY_PROFILE_FIELD_LIMITS.zip, SEMINARY_PROFILE_MESSAGES.fieldTooLong),
  countryId: z.string(),
  phone: optionalPhone(SEMINARY_PROFILE_MESSAGES.phoneInvalid),
  fax: optionalPhone(SEMINARY_PROFILE_MESSAGES.faxInvalid),
  email: z.string().trim().min(1, SEMINARY_PROFILE_MESSAGES.emailRequired).max(SEMINARY_PROFILE_FIELD_LIMITS.email, SEMINARY_PROFILE_MESSAGES.emailInvalid).refine((value) => value === '' || EMAIL_PATTERN.test(value), SEMINARY_PROFILE_MESSAGES.emailInvalid),
  website: z.string().trim().max(SEMINARY_PROFILE_FIELD_LIMITS.website).refine((value) => value === '' || WEBSITE_PATTERN.test(value), SEMINARY_PROFILE_MESSAGES.websiteInvalid),
  academicYear: z.string().trim().min(1, SEMINARY_PROFILE_MESSAGES.academicYearRequired).refine((value) => value === '' || ACADEMIC_YEAR_PATTERN.test(value), SEMINARY_PROFILE_MESSAGES.academicYearInvalid),
  ownerType: z.string(),
  owner: z.string(),
  province: z.string(),
  locatedIn: z.string(),
  status: z.string(),
}).refine((values) => values.type === SEMINARY_TYPE_IDS.minor || values.stagesOffered.length > 0, { path: ['stagesOffered'], message: SEMINARY_PROFILE_MESSAGES.stagesRequired })
  .refine((values) => values.countryId !== SEMINARY_PROFILE_UNITED_STATES_COUNTRY_ID || values.zipCode === '' || SEMINARY_PROFILE_US_ZIP_PATTERN.test(values.zipCode), { path: ['zipCode'], message: SEMINARY_PROFILE_MESSAGES.zipUnitedStates })
  .refine((values) => values.type !== SEMINARY_TYPE_IDS.religious || values.ownerType === 'Congregation', { path: ['type'], message: SEMINARY_PROFILE_MESSAGES.religiousOwner })
