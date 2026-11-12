import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'

/** The column sizes of Parish.Institution (script 074) and the rules of the API validators (`InstitutionLimits`, `InstitutionDTOValidator`); the API is authoritative. */
export const INSTITUTION_FIELD_LIMITS = Object.freeze({
  code: 20, name: 200, motto: 200, statement: 500, address: 255, city: 100, zip: 20, phone: 20, phoneMinDigits: 10, email: 255, website: 255, notes: 4000,
} as const)

/** The page size of the person picker (one search returns at most this many people). */
export const PERSON_SEARCH_PAGE_SIZE = 20

/** The United States is country 1 in the API; its zip code is `12345` or `12345-6789` (other countries: free text; the legacy forced the format for every country). */
export const INSTITUTION_UNITED_STATES_ID = '1'

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const INSTITUTION_MESSAGES = Object.freeze({
  codeRequired: 'Institution Id Is Required.',
  codeTooLong: 'Institution Id Must Be 20 Characters Or Fewer.',
  nameRequired: 'Institution Name Is Required.',
  nameTooLong: 'Institution Name Must Be 200 Characters Or Fewer.',
  startDateRequired: 'Start Date Is Required.',
  startDateInFuture: 'Start Date Cannot Be In The Future.',
  establishmentDateRequired: 'Establishment Date Is Required.',
  establishmentDateInFuture: 'Establishment Date Cannot Be In The Future.',
  establishmentBeforeStart: 'Establishment Date Cannot Be Before The Start Date.',
  mottoTooLong: 'Motto Must Be 200 Characters Or Fewer.',
  visionTooLong: 'Vision Must Be 500 Characters Or Fewer.',
  missionTooLong: 'Mission Must Be 500 Characters Or Fewer.',
  address1Required: 'Address Line 1 Is Required.',
  addressTooLong: 'An Address Line Must Be 255 Characters Or Fewer.',
  cityRequired: 'City Is Required.',
  cityTooLong: 'City Must Be 100 Characters Or Fewer.',
  countryRequired: 'Country Is Required.',
  stateRequired: 'State Is Required For The Selected Country.',
  zipRequired: 'Zip Code Is Required.',
  zipTooLong: 'Zip Code Must Be 20 Characters Or Fewer.',
  zipInvalidUnitedStates: 'Zip Code Must Be 5 Digits Or In The Format Of ZIP+4.',
  mobileRequired: 'Mobile Number Is Required.',
  mobileInvalid: 'Enter A Valid Mobile Number With At Least 10 Digits.',
  landlineInvalid: 'Enter A Valid Phone Number With At Least 10 Digits.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email Address.',
  websiteInvalid: 'Enter A Valid Website Address Starting With http:// Or https://.',
  notesTooLong: 'Additional Notes Must Be 4000 Characters Or Fewer.',
  personTypeRequired: 'The Selected Member Type Is Not Valid.',
  personRequired: 'Member Is Required.',
  roleRequired: 'Role Is Required.',
  dateFromRequired: 'Date From Is Required.',
  dateFromInFuture: 'Date From Cannot Be In The Future.',
  dateFromBeforeEstablishment: 'Date From Cannot Be Before The Establishment Date Of The Institution.',
  dateToInFuture: 'Date To Cannot Be In The Future.',
  dateToBeforeDateFrom: 'Date To Cannot Be Before Date From.',
} as const)

const PHONE_PATTERN = /^[0-9+()\-.\s]+$/
const UNITED_STATES_ZIP = /^\d{5}(-\d{4})?$/

const digitsOf = (text: string): number => text.replace(/\D/g, '').length
const validPhone = (value: string): boolean => value.length <= INSTITUTION_FIELD_LIMITS.phone && PHONE_PATTERN.test(value) && digitsOf(value) >= INSTITUTION_FIELD_LIMITS.phoneMinDigits

const isHttpUrl = (value: string): boolean => {
  try {
    const url = new URL(value)
    return url.protocol === 'http:' || url.protocol === 'https:'
  } catch {
    return false
  }
}

const text = (max: number, message: string) => z.string().trim().max(max, message)

/**
 * The schema of the institution form: a preview of the API validator with the same texts. `stateRequired(countryId)` says whether the chosen country has
 * states. The server checks everything again, and also that the code and the e-mail are free in the parish.
 */
export const institutionSchema = (stateRequired: (countryId: string) => boolean) =>
  z
    .object({
      code: text(INSTITUTION_FIELD_LIMITS.code, INSTITUTION_MESSAGES.codeTooLong).min(1, INSTITUTION_MESSAGES.codeRequired),
      name: text(INSTITUTION_FIELD_LIMITS.name, INSTITUTION_MESSAGES.nameTooLong).min(1, INSTITUTION_MESSAGES.nameRequired),
      isManagedByParish: z.boolean(),
      startedOn: z.string().min(1, INSTITUTION_MESSAGES.startDateRequired),
      establishedOn: z.string().min(1, INSTITUTION_MESSAGES.establishmentDateRequired),
      motto: text(INSTITUTION_FIELD_LIMITS.motto, INSTITUTION_MESSAGES.mottoTooLong),
      vision: text(INSTITUTION_FIELD_LIMITS.statement, INSTITUTION_MESSAGES.visionTooLong),
      mission: text(INSTITUTION_FIELD_LIMITS.statement, INSTITUTION_MESSAGES.missionTooLong),
      addressLine1: text(INSTITUTION_FIELD_LIMITS.address, INSTITUTION_MESSAGES.addressTooLong).min(1, INSTITUTION_MESSAGES.address1Required),
      addressLine2: text(INSTITUTION_FIELD_LIMITS.address, INSTITUTION_MESSAGES.addressTooLong),
      city: text(INSTITUTION_FIELD_LIMITS.city, INSTITUTION_MESSAGES.cityTooLong).min(1, INSTITUTION_MESSAGES.cityRequired),
      countryId: z.string().min(1, INSTITUTION_MESSAGES.countryRequired),
      stateId: z.string(),
      zipCode: text(INSTITUTION_FIELD_LIMITS.zip, INSTITUTION_MESSAGES.zipTooLong).min(1, INSTITUTION_MESSAGES.zipRequired),
      mobile: z.string().trim().min(1, INSTITUTION_MESSAGES.mobileRequired).refine(validPhone, INSTITUTION_MESSAGES.mobileInvalid),
      landline: z.string().trim().refine((value) => value === '' || validPhone(value), INSTITUTION_MESSAGES.landlineInvalid),
      email: z.string().trim().min(1, INSTITUTION_MESSAGES.emailRequired).max(INSTITUTION_FIELD_LIMITS.email, INSTITUTION_MESSAGES.emailInvalid).pipe(z.email(INSTITUTION_MESSAGES.emailInvalid)),
      website: z.string().trim().refine((value) => value === '' || (value.length <= INSTITUTION_FIELD_LIMITS.website && isHttpUrl(value)), INSTITUTION_MESSAGES.websiteInvalid),
      notes: text(INSTITUTION_FIELD_LIMITS.notes, INSTITUTION_MESSAGES.notesTooLong),
    })
    .superRefine((v, ctx) => {
      if (isFutureIsoDate(v.startedOn)) ctx.addIssue({ code: 'custom', path: ['startedOn'], message: INSTITUTION_MESSAGES.startDateInFuture })
      if (isFutureIsoDate(v.establishedOn)) ctx.addIssue({ code: 'custom', path: ['establishedOn'], message: INSTITUTION_MESSAGES.establishmentDateInFuture })
      else if (v.startedOn !== '' && v.establishedOn !== '' && v.establishedOn < v.startedOn) ctx.addIssue({ code: 'custom', path: ['establishedOn'], message: INSTITUTION_MESSAGES.establishmentBeforeStart })
      if (v.countryId !== '' && stateRequired(v.countryId) && v.stateId === '') ctx.addIssue({ code: 'custom', path: ['stateId'], message: INSTITUTION_MESSAGES.stateRequired })
      if (v.countryId === INSTITUTION_UNITED_STATES_ID && v.zipCode !== '' && !UNITED_STATES_ZIP.test(v.zipCode)) ctx.addIssue({ code: 'custom', path: ['zipCode'], message: INSTITUTION_MESSAGES.zipInvalidUnitedStates })
    })

/**
 * The schema of the office bearer dialog: a member type, a person, a role, Date From (required, not before the establishment date of the institution, not in
 * the future) and Date To (not before Date From, not in the future). The server checks again that the person is of the type in the parish and the office is free.
 */
export const institutionMemberSchema = (establishedOn: string) =>
  z
    .object({
      personType: z.string().min(1, INSTITUTION_MESSAGES.personTypeRequired),
      personId: z.string().min(1, INSTITUTION_MESSAGES.personRequired),
      managementRoleId: z.string().min(1, INSTITUTION_MESSAGES.roleRequired),
      dateFrom: z.string().min(1, INSTITUTION_MESSAGES.dateFromRequired),
      dateTo: z.string(),
      isActive: z.boolean(),
    })
    .superRefine((v, ctx) => {
      if (isFutureIsoDate(v.dateFrom)) ctx.addIssue({ code: 'custom', path: ['dateFrom'], message: INSTITUTION_MESSAGES.dateFromInFuture })
      else if (establishedOn !== '' && v.dateFrom !== '' && v.dateFrom < establishedOn) ctx.addIssue({ code: 'custom', path: ['dateFrom'], message: INSTITUTION_MESSAGES.dateFromBeforeEstablishment })
      if (v.dateTo === '') return
      if (isFutureIsoDate(v.dateTo)) ctx.addIssue({ code: 'custom', path: ['dateTo'], message: INSTITUTION_MESSAGES.dateToInFuture })
      else if (v.dateFrom !== '' && v.dateTo < v.dateFrom) ctx.addIssue({ code: 'custom', path: ['dateTo'], message: INSTITUTION_MESSAGES.dateToBeforeDateFrom })
    })
