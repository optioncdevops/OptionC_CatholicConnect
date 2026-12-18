import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'

/*
 * Form rules of the diocese details screen: a preview of the API validator (`DioceseDTOValidator`, authoritative) with the same limits
 * (the dbo.Diocese column sizes) and the legacy formats (zip code, at least 10 digits for a phone, digits only for a fax).
 */

/** Column sizes of dbo.Diocese and the phone, fax and zip rules of the API validator. */
export const DIOCESE_FIELD_LIMITS = Object.freeze({
  name: 250,
  motto: 50,
  address: 255,
  city: 50,
  zip: 10,
  email: 255,
  phone: 20,
  fax: 15,
  website: 255,
} as const)

/** The texts of the form rules: Title Case sentences that name the field. */
export const DIOCESE_MESSAGES = Object.freeze({
  nameRequired: 'Diocese Name Is Required.',
  nameTooLong: 'Diocese Name Is Too Long.',
  mottoTooLong: 'Motto Is Too Long.',
  bishopRequired: 'Bishop Is Required.',
  bishopSecretaryRequired: "Bishop's Secretary Is Required.",
  vicarGeneralRequired: 'Vicar General Is Required.',
  administratorRequired: 'Administrator Is Required.',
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
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email Address.',
  mobileRequired: 'Mobile Number Is Required.',
  mobileInvalid: 'Enter A Mobile Number As (999) 999-9999.',
  phoneInvalid: 'Enter A Phone Number As (999) 999-9999.',
  faxInvalid: 'Fax Must Contain Digits Only.',
  websiteInvalid: 'Enter A Valid Website Address Starting With Http Or Https.',
} as const)

const ZIP_PATTERN = /^\d{5}(-\d{4})?$/
/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/
const FAX_PATTERN = /^\d+$/
const WEBSITE_PATTERN = /^https?:\/\/\S+$/i

const optionalText = (max: number, tooLong: string) => z.string().trim().max(max, tooLong)

/** The schema of the diocese details form (every field is text; `toInput` of the module turns it into the API body). */
export const dioceseSchema = z
  .object({
    code: z.string(),
    name: z.string().trim().min(1, DIOCESE_MESSAGES.nameRequired).max(DIOCESE_FIELD_LIMITS.name, DIOCESE_MESSAGES.nameTooLong),
    motto: optionalText(DIOCESE_FIELD_LIMITS.motto, DIOCESE_MESSAGES.mottoTooLong),
    bishopId: z.string().min(1, DIOCESE_MESSAGES.bishopRequired),
    bishopSecretaryId: z.string().min(1, DIOCESE_MESSAGES.bishopSecretaryRequired),
    vicarGeneralId: z.string().min(1, DIOCESE_MESSAGES.vicarGeneralRequired),
    administratorId: z.string().min(1, DIOCESE_MESSAGES.administratorRequired),
    startedOn: z.string().min(1, DIOCESE_MESSAGES.startedOnRequired).refine((value) => !isFutureIsoDate(value), DIOCESE_MESSAGES.startedOnFuture),
    establishedOn: z.string().min(1, DIOCESE_MESSAGES.establishedOnRequired).refine((value) => !isFutureIsoDate(value), DIOCESE_MESSAGES.establishedOnFuture),
    addressLine1: z.string().trim().min(1, DIOCESE_MESSAGES.addressLine1Required).max(DIOCESE_FIELD_LIMITS.address, DIOCESE_MESSAGES.addressLineTooLong),
    addressLine2: optionalText(DIOCESE_FIELD_LIMITS.address, DIOCESE_MESSAGES.addressLineTooLong),
    city: z.string().trim().min(1, DIOCESE_MESSAGES.cityRequired).max(DIOCESE_FIELD_LIMITS.city, DIOCESE_MESSAGES.cityTooLong),
    countryId: z.string().min(1, DIOCESE_MESSAGES.countryRequired),
    stateId: z.string().min(1, DIOCESE_MESSAGES.stateRequired),
    zipCode: z.string().trim().min(1, DIOCESE_MESSAGES.zipRequired).regex(ZIP_PATTERN, DIOCESE_MESSAGES.zipInvalid),
    email: z.string().trim().min(1, DIOCESE_MESSAGES.emailRequired).max(DIOCESE_FIELD_LIMITS.email, DIOCESE_MESSAGES.emailInvalid).pipe(z.email(DIOCESE_MESSAGES.emailInvalid)),
    mobile: z.string().trim().min(1, DIOCESE_MESSAGES.mobileRequired).max(DIOCESE_FIELD_LIMITS.phone, DIOCESE_MESSAGES.mobileInvalid).regex(PHONE_PATTERN, DIOCESE_MESSAGES.mobileInvalid),
    phone: z.string().trim().max(DIOCESE_FIELD_LIMITS.phone, DIOCESE_MESSAGES.phoneInvalid).refine((value) => value === '' || PHONE_PATTERN.test(value), DIOCESE_MESSAGES.phoneInvalid),
    fax: z.string().trim().max(DIOCESE_FIELD_LIMITS.fax, DIOCESE_MESSAGES.faxInvalid).refine((value) => value === '' || FAX_PATTERN.test(value), DIOCESE_MESSAGES.faxInvalid),
    website: z.string().trim().max(DIOCESE_FIELD_LIMITS.website, DIOCESE_MESSAGES.websiteInvalid).refine((value) => value === '' || WEBSITE_PATTERN.test(value), DIOCESE_MESSAGES.websiteInvalid),
    history: z.string(),
    notes: z.string(),
  })
  .refine((v) => v.startedOn === '' || v.establishedOn === '' || v.establishedOn >= v.startedOn, { path: ['establishedOn'], message: DIOCESE_MESSAGES.establishedOnBeforeStart })
