import { z } from 'zod'

/** The column sizes of Event.OrganizationProfile (the legacy lengths 100, 50, 10 and 15; 250 for the name and 255 for e-mail, web and social links); the API validator is authoritative. */
export const ORGANIZATION_PROFILE_FIELD_LIMITS = Object.freeze({
  organizationName: 250,
  address: 100,
  city: 50,
  zip: 10,
  phone: 15,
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
  phoneInvalid: 'Phone Can Only Contain Digits And The Characters + ( ) - . And Spaces, Up To 15 Characters.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email Address.',
  linkTooLong: 'A Web Address Must Be 255 Characters Or Fewer.',
} as const)

/** Digits and the mask characters of a phone number. */
const PHONE_PATTERN = /^[0-9+()\-.\s]+$/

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
        .refine((value) => value === '' || (value.length <= ORGANIZATION_PROFILE_FIELD_LIMITS.phone && PHONE_PATTERN.test(value)), ORGANIZATION_PROFILE_MESSAGES.phoneInvalid),
      email: z
        .string()
        .trim()
        .min(1, ORGANIZATION_PROFILE_MESSAGES.emailRequired)
        .max(ORGANIZATION_PROFILE_FIELD_LIMITS.email, ORGANIZATION_PROFILE_MESSAGES.emailInvalid)
        .pipe(z.email(ORGANIZATION_PROFILE_MESSAGES.emailInvalid)),
      webAddress: link,
      twitter: link,
      facebook: link,
    })
    .superRefine((v, ctx) => {
      if (v.countryId !== '' && stateRequired(v.countryId) && v.stateId === '') ctx.addIssue({ code: 'custom', path: ['stateId'], message: ORGANIZATION_PROFILE_MESSAGES.stateRequired })
    })
