import { z } from 'zod'

/** The column sizes of Event.OrganizationProfile (the legacy lengths 100, 50, 10 and 15; 250 for the name and 255 for e-mail, web and social links); the API validator is authoritative. */
export const ORGANIZATION_PROFILE_FIELD_LIMITS = Object.freeze({
  organizationName: 250,
  address: 100,
  city: 50,
  zip: 10,
  phone: 20,
  email: 255,
  link: 255,
} as const)

/** The texts of the form rules (the same as the API validator where the API has one). */
export const ORGANIZATION_PROFILE_MESSAGES = Object.freeze({
  nameRequired: 'Organization name is required.',
  nameTooLong: 'Organization name must be 250 characters or fewer.',
  addressTooLong: 'An address line must be 100 characters or fewer.',
  addressInvalid: 'Address must be at least 3 characters and contain a letter.',
  cityInvalid: 'City must be at least 2 characters and use letters, spaces, apostrophes, hyphens and dots only.',
  cityTooLong: 'City must be 50 characters or fewer.',
  countryRequired: 'Country is required.',
  stateRequired: 'State is required for the selected country.',
  zipTooLong: 'Zip code must be 10 characters or fewer.',
  zipInvalid: 'Enter a valid zip code.',
  phoneRequired: 'Phone is required.',
  phoneInvalid: 'Enter a phone number as (999) 999-9999.',
  emailRequired: 'Email is required.',
  emailInvalid: 'Enter a valid email address.',
  linkTooLong: 'Web address, x and Facebook must be at most 255 characters.',
  webAddressInvalid: 'Web address must be a valid HTTP or HTTPS address.',
} as const)

/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/
/** The shortest address line 1 and city when one is given (the API validator has the same limits). */
const ADDRESS_MIN = 3
const CITY_MIN = 2
/** An address holds at least one letter. */
const ADDRESS_PATTERN = /\p{L}/u
/** A city is letters, spaces, apostrophes, hyphens and dots. */
const CITY_PATTERN = /^[\p{L}\p{M} '.-]+$/u
/** A US zip code as the form shapes it while it is typed: `12345` or `12345-6789`. */
const ZIP_PATTERN = /^\d{5}(-\d{4})?$/

/** An http or https address with a host (`OrganizationProfileDTOValidator`). */
const WEB_ADDRESS_PATTERN = /^https?:\/\/[^\s/$.?#][^\s]*$/i

/** The hint under the X and Facebook fields: both are saved as typed and only their length is checked. */

const link = z.string().trim().max(ORGANIZATION_PROFILE_FIELD_LIMITS.link, ORGANIZATION_PROFILE_MESSAGES.linkTooLong)

/**
 * The schema of the organization profile form: a preview of the API validator with the same texts. `stateRequired(countryId)` says whether the
 * chosen country has states. The server checks everything again, and also that the state belongs to the country.
 */
export const organizationProfileSchema = (stateRequired: (countryId: string) => boolean) =>
  z
    .object({
      organizationName: z.string().trim().min(1, ORGANIZATION_PROFILE_MESSAGES.nameRequired).max(ORGANIZATION_PROFILE_FIELD_LIMITS.organizationName, ORGANIZATION_PROFILE_MESSAGES.nameTooLong),
      addressLine1: z.string().trim().max(ORGANIZATION_PROFILE_FIELD_LIMITS.address, ORGANIZATION_PROFILE_MESSAGES.addressTooLong).refine((value) => value === '' || (value.length >= ADDRESS_MIN && ADDRESS_PATTERN.test(value)), ORGANIZATION_PROFILE_MESSAGES.addressInvalid),
      addressLine2: z.string().trim().max(ORGANIZATION_PROFILE_FIELD_LIMITS.address, ORGANIZATION_PROFILE_MESSAGES.addressTooLong),
      city: z.string().trim().max(ORGANIZATION_PROFILE_FIELD_LIMITS.city, ORGANIZATION_PROFILE_MESSAGES.cityTooLong).refine((value) => value === '' || (value.length >= CITY_MIN && CITY_PATTERN.test(value)), ORGANIZATION_PROFILE_MESSAGES.cityInvalid),
      countryId: z.string().min(1, ORGANIZATION_PROFILE_MESSAGES.countryRequired),
      stateId: z.string(),
      zipCode: z.string().trim().max(ORGANIZATION_PROFILE_FIELD_LIMITS.zip, ORGANIZATION_PROFILE_MESSAGES.zipTooLong).refine((value) => value === '' || ZIP_PATTERN.test(value), ORGANIZATION_PROFILE_MESSAGES.zipInvalid),
      phone: z
        .string()
        .trim()
        .min(1, ORGANIZATION_PROFILE_MESSAGES.phoneRequired)
        .max(ORGANIZATION_PROFILE_FIELD_LIMITS.phone, ORGANIZATION_PROFILE_MESSAGES.phoneInvalid)
        .regex(PHONE_PATTERN, ORGANIZATION_PROFILE_MESSAGES.phoneInvalid),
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
