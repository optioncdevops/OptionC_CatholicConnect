import { z } from 'zod'

/** The column sizes of Event.OrganizationProfile (the legacy lengths 100, 50, 10 and 15; 250 for the name and 255 for e-mail, web and social links); the API validator is authoritative. */
export const ORGANIZATION_PROFILE_FIELD_LIMITS = Object.freeze({
  organizationName: 250,
  address: 100,
  city: 50,
  zip: 10,
  phone: 20,
  phoneDigitsMin: 10,
  phoneDigitsMax: 15,
  email: 255,
  link: 255,
} as const)

/** The texts of the form rules (the same as the API validator where the API has one). */
export const ORGANIZATION_PROFILE_MESSAGES = Object.freeze({
  nameRequired: 'Organization Name Is Required.',
  nameTooLong: 'Organization Name Must Be 250 Characters Or Fewer.',
  addressTooLong: 'An Address Line Must Be 100 Characters Or Fewer.',
  cityTooLong: 'City Must Be 50 Characters Or Fewer.',
  countryRequired: 'Country Is Required.',
  stateRequired: 'State Is Required For The Selected Country.',
  zipTooLong: 'Zip Code Must Be 10 Characters Or Fewer.',
  phoneRequired: 'Phone Is Required.',
  phoneInvalid: 'Phone Number Must Have 10 To 15 Digits.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email Address.',
  linkTooLong: 'Web Address, Twitter And Facebook Must Be At Most 255 Characters.',
  webAddressInvalid: 'Web Address Must Be A Valid Http Or Https Address.',
} as const)

/** Digits, spaces, parentheses, hyphens, dots and a leading plus (`ContactLimits.PhonePattern`: the same rule as the contact phone). */
const PHONE_PATTERN = /^\+?[0-9 ().-]+$/
const NON_DIGITS = /\D/g

/** An http or https address with a host (`OrganizationProfileDTOValidator`). */
const WEB_ADDRESS_PATTERN = /^https?:\/\/[^\s/$.?#][^\s]*$/i

/** True when the text holds 10 to 15 digits. */
const hasPhoneDigits = (phone: string): boolean => {
  const digits = phone.replace(NON_DIGITS, '').length
  return digits >= ORGANIZATION_PROFILE_FIELD_LIMITS.phoneDigitsMin && digits <= ORGANIZATION_PROFILE_FIELD_LIMITS.phoneDigitsMax
}

/** The hint under the X / Twitter and Facebook fields: both are saved as typed and only their length is checked. */
export const SOCIAL_LINK_HINT = `A link or a handle. It is saved as typed (up to ${String(ORGANIZATION_PROFILE_FIELD_LIMITS.link)} characters); the address is not checked.`

const link = z.string().trim().max(ORGANIZATION_PROFILE_FIELD_LIMITS.link, ORGANIZATION_PROFILE_MESSAGES.linkTooLong)

/**
 * The schema of the organization profile form: a preview of the API validator with the same texts. `stateRequired(countryId)` says whether the
 * chosen country has states. The server checks everything again, and also that the state belongs to the country.
 */
export const organizationProfileSchema = (stateRequired: (countryId: string) => boolean) =>
  z
    .object({
      organizationName: z.string().trim().min(1, ORGANIZATION_PROFILE_MESSAGES.nameRequired).max(ORGANIZATION_PROFILE_FIELD_LIMITS.organizationName, ORGANIZATION_PROFILE_MESSAGES.nameTooLong),
      addressLine1: z.string().trim().max(ORGANIZATION_PROFILE_FIELD_LIMITS.address, ORGANIZATION_PROFILE_MESSAGES.addressTooLong),
      addressLine2: z.string().trim().max(ORGANIZATION_PROFILE_FIELD_LIMITS.address, ORGANIZATION_PROFILE_MESSAGES.addressTooLong),
      city: z.string().trim().max(ORGANIZATION_PROFILE_FIELD_LIMITS.city, ORGANIZATION_PROFILE_MESSAGES.cityTooLong),
      countryId: z.string().min(1, ORGANIZATION_PROFILE_MESSAGES.countryRequired),
      stateId: z.string(),
      zipCode: z.string().trim().max(ORGANIZATION_PROFILE_FIELD_LIMITS.zip, ORGANIZATION_PROFILE_MESSAGES.zipTooLong),
      phone: z
        .string()
        .trim()
        .min(1, ORGANIZATION_PROFILE_MESSAGES.phoneRequired)
        .max(ORGANIZATION_PROFILE_FIELD_LIMITS.phone, ORGANIZATION_PROFILE_MESSAGES.phoneInvalid)
        .regex(PHONE_PATTERN, ORGANIZATION_PROFILE_MESSAGES.phoneInvalid)
        .refine(hasPhoneDigits, ORGANIZATION_PROFILE_MESSAGES.phoneInvalid),
      email: z
        .string()
        .trim()
        .min(1, ORGANIZATION_PROFILE_MESSAGES.emailRequired)
        .max(ORGANIZATION_PROFILE_FIELD_LIMITS.email, ORGANIZATION_PROFILE_MESSAGES.emailInvalid)
        .pipe(z.email(ORGANIZATION_PROFILE_MESSAGES.emailInvalid)),
      webAddress: link.refine((value) => value === '' || WEB_ADDRESS_PATTERN.test(value), ORGANIZATION_PROFILE_MESSAGES.webAddressInvalid),
      twitter: link,
      facebook: link,
      industryId: z.string(),
      businessTypeId: z.string(),
      currencyCode: z.string(),
    })
    .superRefine((v, ctx) => {
      if (v.countryId !== '' && stateRequired(v.countryId) && v.stateId === '') ctx.addIssue({ code: 'custom', path: ['stateId'], message: ORGANIZATION_PROFILE_MESSAGES.stateRequired })
    })
