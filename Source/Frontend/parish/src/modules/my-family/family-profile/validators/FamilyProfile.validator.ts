import { z } from 'zod'

/** The column sizes of Parish.Family the Head of Family's update checks (the API's `FamilyLimits`, the same as the family form); the API is authoritative. */
export const FAMILY_PROFILE_FIELD_LIMITS = Object.freeze({ phone: 20, email: 255, address: 255, city: 100, zip: 10 } as const)

/** The United States is country 1 in the API; its zip code is `12345` or `12345-6789` (other countries: free text). */
export const FAMILY_PROFILE_UNITED_STATES_ID = '1'

/** The texts of the form rules (the same as the API validator). */
export const FAMILY_PROFILE_MESSAGES = Object.freeze({
  homePhoneRequired: 'Home Phone Is Required.',
  homePhoneInvalid: 'Enter A Home Phone As (999) 999-9999.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email Address.',
  address1Required: 'Address Line 1 Is Required.',
  addressTooLong: 'An Address Line Must Be 255 Characters Or Fewer.',
  cityRequired: 'City Is Required.',
  cityTooLong: 'City Must Be 100 Characters Or Fewer.',
  countryRequired: 'Country Is Required.',
  stateRequired: 'State Is Required For The Selected Country.',
  zipRequired: 'Zip Code Is Required.',
  zipTooLong: 'Zip Code Must Be 10 Characters Or Fewer.',
  zipInvalidUnitedStates: 'Zip Code Must Be 5 Digits Or In The Format Of ZIP+4.',
} as const)

/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/
const UNITED_STATES_ZIP = /^\d{5}(-\d{4})?$/

/**
 * The schema of the Edit Family Info dialog: a preview of the API validator with the same texts. `stateRequired(countryId)` says whether the chosen
 * country has states; the mailing fields are checked only when the mailing address differs. The server checks everything again, and also that the
 * e-mail belongs to no other family.
 */
export const familyProfileSchema = (stateRequired: (countryId: string) => boolean) =>
  z
    .object({
      homePhone: z.string().trim().min(1, FAMILY_PROFILE_MESSAGES.homePhoneRequired).regex(PHONE_PATTERN, FAMILY_PROFILE_MESSAGES.homePhoneInvalid),
      email: z.string().trim().min(1, FAMILY_PROFILE_MESSAGES.emailRequired).max(FAMILY_PROFILE_FIELD_LIMITS.email, FAMILY_PROFILE_MESSAGES.emailInvalid).pipe(z.email(FAMILY_PROFILE_MESSAGES.emailInvalid)),
      addressLine1: z.string().trim().min(1, FAMILY_PROFILE_MESSAGES.address1Required).max(FAMILY_PROFILE_FIELD_LIMITS.address, FAMILY_PROFILE_MESSAGES.addressTooLong),
      addressLine2: z.string().trim().max(FAMILY_PROFILE_FIELD_LIMITS.address, FAMILY_PROFILE_MESSAGES.addressTooLong),
      city: z.string().trim().min(1, FAMILY_PROFILE_MESSAGES.cityRequired).max(FAMILY_PROFILE_FIELD_LIMITS.city, FAMILY_PROFILE_MESSAGES.cityTooLong),
      countryId: z.string().min(1, FAMILY_PROFILE_MESSAGES.countryRequired),
      stateId: z.string(),
      zipCode: z.string().trim().min(1, FAMILY_PROFILE_MESSAGES.zipRequired).max(FAMILY_PROFILE_FIELD_LIMITS.zip, FAMILY_PROFILE_MESSAGES.zipTooLong),
      isMailingSameAsPhysical: z.boolean(),
      mailingAddressLine1: z.string().trim().max(FAMILY_PROFILE_FIELD_LIMITS.address, FAMILY_PROFILE_MESSAGES.addressTooLong),
      mailingAddressLine2: z.string().trim().max(FAMILY_PROFILE_FIELD_LIMITS.address, FAMILY_PROFILE_MESSAGES.addressTooLong),
      mailingCity: z.string().trim().max(FAMILY_PROFILE_FIELD_LIMITS.city, FAMILY_PROFILE_MESSAGES.cityTooLong),
      mailingCountryId: z.string(),
      mailingStateId: z.string(),
      mailingZipCode: z.string().trim().max(FAMILY_PROFILE_FIELD_LIMITS.zip, FAMILY_PROFILE_MESSAGES.zipTooLong),
    })
    .superRefine((v, ctx) => {
      if (v.countryId !== '' && stateRequired(v.countryId) && v.stateId === '') ctx.addIssue({ code: 'custom', path: ['stateId'], message: FAMILY_PROFILE_MESSAGES.stateRequired })
      if (v.countryId === FAMILY_PROFILE_UNITED_STATES_ID && v.zipCode !== '' && !UNITED_STATES_ZIP.test(v.zipCode)) ctx.addIssue({ code: 'custom', path: ['zipCode'], message: FAMILY_PROFILE_MESSAGES.zipInvalidUnitedStates })
      if (v.isMailingSameAsPhysical) return
      if (v.mailingAddressLine1 === '') ctx.addIssue({ code: 'custom', path: ['mailingAddressLine1'], message: FAMILY_PROFILE_MESSAGES.address1Required })
      if (v.mailingCity === '') ctx.addIssue({ code: 'custom', path: ['mailingCity'], message: FAMILY_PROFILE_MESSAGES.cityRequired })
      if (v.mailingCountryId === '') ctx.addIssue({ code: 'custom', path: ['mailingCountryId'], message: FAMILY_PROFILE_MESSAGES.countryRequired })
      else if (stateRequired(v.mailingCountryId) && v.mailingStateId === '') ctx.addIssue({ code: 'custom', path: ['mailingStateId'], message: FAMILY_PROFILE_MESSAGES.stateRequired })
      if (v.mailingZipCode === '') ctx.addIssue({ code: 'custom', path: ['mailingZipCode'], message: FAMILY_PROFILE_MESSAGES.zipRequired })
      else if (v.mailingCountryId === FAMILY_PROFILE_UNITED_STATES_ID && !UNITED_STATES_ZIP.test(v.mailingZipCode)) ctx.addIssue({ code: 'custom', path: ['mailingZipCode'], message: FAMILY_PROFILE_MESSAGES.zipInvalidUnitedStates })
    })
