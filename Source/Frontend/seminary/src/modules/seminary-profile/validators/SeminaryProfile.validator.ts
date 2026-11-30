import { z } from 'zod'

/** Field sizes of the seminary record; the API validator is authoritative. */
export const SEMINARY_PROFILE_FIELD_LIMITS = Object.freeze({ name: 150, abbreviation: 10, address: 200, city: 100, state: 100, country: 100, phone: 14, email: 255, website: 255, academicYear: 9 } as const)

/** The seminary types of the Seminary Portal (only these three). */
export const SEMINARY_TYPES = ['Minor Seminary', 'Major Seminary', 'Religious Seminary'] as const

const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/
const WEBSITE_PATTERN = /^https?:\/\/[^\s.]+\.\S+$/
const ACADEMIC_YEAR_PATTERN = /^\d{4}-\d{4}$/

export const SEMINARY_PROFILE_MESSAGES = Object.freeze({
  nameRequired: 'Seminary Name Is Required.',
  abbreviationRequired: 'Abbreviation Is Required.',
  typeRequired: 'Seminary Type Is Required.',
  stagesRequired: 'Choose At Least One Formation Stage Offered.',
  addressRequired: 'Address Is Required.',
  cityRequired: 'City Is Required.',
  stateRequired: 'State Is Required.',
  countryRequired: 'Country Is Required.',
  phoneInvalid: 'Enter A Valid Phone Number.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email.',
  websiteInvalid: 'Enter A Valid Website (https://...).',
  academicYearRequired: 'Current Academic Year Is Required.',
  academicYearInvalid: 'Enter The Academic Year As 2026-2027.',
} as const)

const text = (limit: number, required: string) => z.string().trim().min(1, required).max(limit)

export const seminaryProfileSchema = z.object({
  name: text(SEMINARY_PROFILE_FIELD_LIMITS.name, SEMINARY_PROFILE_MESSAGES.nameRequired),
  abbreviation: text(SEMINARY_PROFILE_FIELD_LIMITS.abbreviation, SEMINARY_PROFILE_MESSAGES.abbreviationRequired),
  type: z.string().refine((value) => (SEMINARY_TYPES as readonly string[]).includes(value), SEMINARY_PROFILE_MESSAGES.typeRequired),
  stagesOffered: z.array(z.string()),
  address: text(SEMINARY_PROFILE_FIELD_LIMITS.address, SEMINARY_PROFILE_MESSAGES.addressRequired),
  city: text(SEMINARY_PROFILE_FIELD_LIMITS.city, SEMINARY_PROFILE_MESSAGES.cityRequired),
  state: text(SEMINARY_PROFILE_FIELD_LIMITS.state, SEMINARY_PROFILE_MESSAGES.stateRequired),
  country: text(SEMINARY_PROFILE_FIELD_LIMITS.country, SEMINARY_PROFILE_MESSAGES.countryRequired),
  phone: z.string().trim().refine((value) => value === '' || PHONE_PATTERN.test(value), SEMINARY_PROFILE_MESSAGES.phoneInvalid),
  email: z.string().trim().min(1, SEMINARY_PROFILE_MESSAGES.emailRequired).max(SEMINARY_PROFILE_FIELD_LIMITS.email).pipe(z.email(SEMINARY_PROFILE_MESSAGES.emailInvalid)),
  website: z.string().trim().max(SEMINARY_PROFILE_FIELD_LIMITS.website).refine((value) => value === '' || WEBSITE_PATTERN.test(value), SEMINARY_PROFILE_MESSAGES.websiteInvalid),
  academicYear: z.string().trim().min(1, SEMINARY_PROFILE_MESSAGES.academicYearRequired).refine((value) => value === '' || ACADEMIC_YEAR_PATTERN.test(value), SEMINARY_PROFILE_MESSAGES.academicYearInvalid),
  ownerType: z.string(),
  owner: z.string(),
  province: z.string(),
  locatedIn: z.string(),
  status: z.string(),
}).refine((values) => values.type === 'Minor Seminary' || values.stagesOffered.length > 0, { path: ['stagesOffered'], message: SEMINARY_PROFILE_MESSAGES.stagesRequired })
