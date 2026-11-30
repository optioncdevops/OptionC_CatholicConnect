import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'

/*
 * Form rules of the mission parish screens: a preview of the API validators (`MissionParishDTOValidator`, `MissionParishUpdateDTOValidator`,
 * authoritative) with the same limits (the dbo.Parish column sizes) and the legacy formats (zip code, at least 10 digits for a phone).
 * Whether the Id is required depends on the diocese setting, which the server decides, so the form only limits its length.
 */

/** Column sizes of dbo.Parish and the phone rule of the API validator. */
export const MISSION_PARISH_FIELD_LIMITS = Object.freeze({
  code: 20,
  name: 250,
  patron: 250,
  address: 255,
  city: 100,
  zip: 10,
  phone: 20,
  email: 255,
  website: 255,
} as const)

/** The texts of the form rules: Title Case sentences that name the field. */
export const MISSION_PARISH_MESSAGES = Object.freeze({
  codeTooLong: 'Id Is Too Long.',
  nameRequired: 'Name Is Required.',
  nameTooLong: 'Name Is Too Long.',
  parishRequired: 'Parish Is Required.',
  patronRequired: 'Patron Is Required.',
  patronTooLong: 'Patron Is Too Long.',
  startedOnRequired: 'Start Date Is Required.',
  startedOnFuture: 'Start Date Cannot Be In The Future.',
  establishedOnRequired: 'Establishment Date Is Required.',
  establishedOnFuture: 'Establishment Date Cannot Be In The Future.',
  establishedOnBeforeStart: 'Establishment Date Cannot Be Before The Start Date.',
  addressLine1Required: 'Address Line 1 Is Required.',
  addressLineTooLong: 'An Address Line Is Too Long.',
  cityRequired: 'City Is Required.',
  cityTooLong: 'City Is Too Long.',
  countryRequired: 'Country Is Required.',
  stateRequired: 'State Is Required.',
  zipRequired: 'Zip Code Is Required.',
  zipInvalid: 'Enter A Valid Zip Code.',
  mobileRequired: 'Mobile Number Is Required.',
  mobileInvalid: 'Enter A Mobile Number As (999) 999-9999.',
  landlineInvalid: 'Enter A Phone Number As (999) 999-9999.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email Address.',
  websiteInvalid: 'Enter A Valid Website Address Starting With Http Or Https.',
} as const)

const ZIP_PATTERN = /^\d{5}(-\d{4})?$/
/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/
const WEBSITE_PATTERN = /^https?:\/\/\S+$/i

/** The schema of the mission parish form (every field is text; `toInput` of the module turns it into the API body). */
export const missionParishSchema = z
  .object({
    code: z.string().trim().max(MISSION_PARISH_FIELD_LIMITS.code, MISSION_PARISH_MESSAGES.codeTooLong),
    name: z.string().trim().min(1, MISSION_PARISH_MESSAGES.nameRequired).max(MISSION_PARISH_FIELD_LIMITS.name, MISSION_PARISH_MESSAGES.nameTooLong),
    patron: z.string().trim().min(1, MISSION_PARISH_MESSAGES.patronRequired).max(MISSION_PARISH_FIELD_LIMITS.patron, MISSION_PARISH_MESSAGES.patronTooLong),
    startedOn: z.string().min(1, MISSION_PARISH_MESSAGES.startedOnRequired).refine((value) => !isFutureIsoDate(value), MISSION_PARISH_MESSAGES.startedOnFuture),
    establishedOn: z.string().min(1, MISSION_PARISH_MESSAGES.establishedOnRequired).refine((value) => !isFutureIsoDate(value), MISSION_PARISH_MESSAGES.establishedOnFuture),
    addressLine1: z.string().trim().min(1, MISSION_PARISH_MESSAGES.addressLine1Required).max(MISSION_PARISH_FIELD_LIMITS.address, MISSION_PARISH_MESSAGES.addressLineTooLong),
    addressLine2: z.string().trim().max(MISSION_PARISH_FIELD_LIMITS.address, MISSION_PARISH_MESSAGES.addressLineTooLong),
    city: z.string().trim().min(1, MISSION_PARISH_MESSAGES.cityRequired).max(MISSION_PARISH_FIELD_LIMITS.city, MISSION_PARISH_MESSAGES.cityTooLong),
    countryId: z.string().min(1, MISSION_PARISH_MESSAGES.countryRequired),
    stateId: z.string().min(1, MISSION_PARISH_MESSAGES.stateRequired),
    zipCode: z.string().trim().min(1, MISSION_PARISH_MESSAGES.zipRequired).regex(ZIP_PATTERN, MISSION_PARISH_MESSAGES.zipInvalid),
    mobile: z.string().trim().min(1, MISSION_PARISH_MESSAGES.mobileRequired).max(MISSION_PARISH_FIELD_LIMITS.phone, MISSION_PARISH_MESSAGES.mobileInvalid).regex(PHONE_PATTERN, MISSION_PARISH_MESSAGES.mobileInvalid),
    landline: z.string().trim().max(MISSION_PARISH_FIELD_LIMITS.phone, MISSION_PARISH_MESSAGES.landlineInvalid).refine((value) => value === '' || PHONE_PATTERN.test(value), MISSION_PARISH_MESSAGES.landlineInvalid),
    email: z.string().trim().min(1, MISSION_PARISH_MESSAGES.emailRequired).max(MISSION_PARISH_FIELD_LIMITS.email, MISSION_PARISH_MESSAGES.emailInvalid).pipe(z.email(MISSION_PARISH_MESSAGES.emailInvalid)),
    website: z.string().trim().max(MISSION_PARISH_FIELD_LIMITS.website, MISSION_PARISH_MESSAGES.websiteInvalid).refine((value) => value === '' || WEBSITE_PATTERN.test(value), MISSION_PARISH_MESSAGES.websiteInvalid),
    history: z.string(),
    notes: z.string(),
    mainParishId: z.string().min(1, MISSION_PARISH_MESSAGES.parishRequired),
  })
  .refine((v) => v.startedOn === '' || v.establishedOn === '' || v.establishedOn >= v.startedOn, { path: ['establishedOn'], message: MISSION_PARISH_MESSAGES.establishedOnBeforeStart })
