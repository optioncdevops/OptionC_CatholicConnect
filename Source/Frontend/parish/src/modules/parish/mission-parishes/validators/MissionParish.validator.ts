import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'

/** The column sizes of dbo.Parish and the rules of the API validators (`ParishPlaceLimits`, `MissionParishDTOValidator`, `MissionParishUpdateDTOValidator`); the API is authoritative. */
export const MISSION_PARISH_FIELD_LIMITS = Object.freeze({ code: 20, name: 250, patron: 250, address: 255, city: 100, zip: 10, phone: 20, phoneMinDigits: 10, email: 255, website: 255 } as const)

/** The United States is country 1 in the API; its zip code is `12345` or `12345-6789` (other countries: free text). */
export const MISSION_PARISH_UNITED_STATES_ID = '1'

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const MISSION_PARISH_MESSAGES = Object.freeze({
  codeRequired: 'Id Is Required.',
  codeTooLong: 'Id Must Be 20 Characters Or Fewer.',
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
} as const)

const PHONE_PATTERN = /^[0-9+()\-.\s]+$/
const UNITED_STATES_ZIP = /^\d{5}(-\d{4})?$/

const digitsOf = (text: string): number => text.replace(/\D/g, '').length
const validPhone = (value: string): boolean => value.length <= MISSION_PARISH_FIELD_LIMITS.phone && PHONE_PATTERN.test(value) && digitsOf(value) >= MISSION_PARISH_FIELD_LIMITS.phoneMinDigits

const isHttpUrl = (value: string): boolean => {
  try {
    const url = new URL(value)
    return url.protocol === 'http:' || url.protocol === 'https:'
  } catch {
    return false
  }
}

/**
 * The schema of the mission parish form: a preview of the API validator with the same texts. `codeRequired` is true on an add when the diocese does
 * not generate codes (the field is then shown); `stateRequired(countryId)` says whether the chosen country has states. The server checks everything
 * again, and also that the code and the e-mail are free.
 */
export const missionParishSchema = (codeRequired: boolean, stateRequired: (countryId: string) => boolean) =>
  z
    .object({
      code: z.string().trim().max(MISSION_PARISH_FIELD_LIMITS.code, MISSION_PARISH_MESSAGES.codeTooLong),
      name: z.string().trim().min(1, MISSION_PARISH_MESSAGES.nameRequired).max(MISSION_PARISH_FIELD_LIMITS.name, MISSION_PARISH_MESSAGES.nameTooLong),
      patron: z.string().trim().min(1, MISSION_PARISH_MESSAGES.patronRequired).max(MISSION_PARISH_FIELD_LIMITS.patron, MISSION_PARISH_MESSAGES.patronTooLong),
      startedOn: z.string().min(1, MISSION_PARISH_MESSAGES.startDateRequired),
      establishedOn: z.string().min(1, MISSION_PARISH_MESSAGES.establishmentDateRequired),
      addressLine1: z.string().trim().min(1, MISSION_PARISH_MESSAGES.address1Required).max(MISSION_PARISH_FIELD_LIMITS.address, MISSION_PARISH_MESSAGES.addressTooLong),
      addressLine2: z.string().trim().max(MISSION_PARISH_FIELD_LIMITS.address, MISSION_PARISH_MESSAGES.addressTooLong),
      city: z.string().trim().min(1, MISSION_PARISH_MESSAGES.cityRequired).max(MISSION_PARISH_FIELD_LIMITS.city, MISSION_PARISH_MESSAGES.cityTooLong),
      countryId: z.string().min(1, MISSION_PARISH_MESSAGES.countryRequired),
      stateId: z.string(),
      zipCode: z.string().trim().min(1, MISSION_PARISH_MESSAGES.zipRequired).max(MISSION_PARISH_FIELD_LIMITS.zip, MISSION_PARISH_MESSAGES.zipTooLong),
      mobile: z.string().trim().min(1, MISSION_PARISH_MESSAGES.mobileRequired).refine(validPhone, MISSION_PARISH_MESSAGES.mobileInvalid),
      landline: z.string().trim().refine((value) => value === '' || validPhone(value), MISSION_PARISH_MESSAGES.landlineInvalid),
      email: z.string().trim().min(1, MISSION_PARISH_MESSAGES.emailRequired).max(MISSION_PARISH_FIELD_LIMITS.email, MISSION_PARISH_MESSAGES.emailInvalid).pipe(z.email(MISSION_PARISH_MESSAGES.emailInvalid)),
      website: z.string().trim().refine((value) => value === '' || (value.length <= MISSION_PARISH_FIELD_LIMITS.website && isHttpUrl(value)), MISSION_PARISH_MESSAGES.websiteInvalid),
      history: z.string(),
      notes: z.string(),
    })
    .superRefine((v, ctx) => {
      if (codeRequired && v.code === '') ctx.addIssue({ code: 'custom', path: ['code'], message: MISSION_PARISH_MESSAGES.codeRequired })
      if (isFutureIsoDate(v.startedOn)) ctx.addIssue({ code: 'custom', path: ['startedOn'], message: MISSION_PARISH_MESSAGES.startDateInFuture })
      if (isFutureIsoDate(v.establishedOn)) ctx.addIssue({ code: 'custom', path: ['establishedOn'], message: MISSION_PARISH_MESSAGES.establishmentDateInFuture })
      else if (v.startedOn !== '' && v.establishedOn !== '' && v.establishedOn < v.startedOn) ctx.addIssue({ code: 'custom', path: ['establishedOn'], message: MISSION_PARISH_MESSAGES.establishmentBeforeStart })
      if (v.countryId !== '' && stateRequired(v.countryId) && v.stateId === '') ctx.addIssue({ code: 'custom', path: ['stateId'], message: MISSION_PARISH_MESSAGES.stateRequired })
      if (v.countryId === MISSION_PARISH_UNITED_STATES_ID && v.zipCode.trim() !== '' && !UNITED_STATES_ZIP.test(v.zipCode.trim())) ctx.addIssue({ code: 'custom', path: ['zipCode'], message: MISSION_PARISH_MESSAGES.zipInvalidUnitedStates })
    })
