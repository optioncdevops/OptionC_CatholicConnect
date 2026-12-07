import { z } from 'zod'

/** Field sizes of a staff member (`SetupLimits` and `AuthenticationLimits` of the Seminary API, columns of `Seminary.UserAccount` and `Seminary.Staff`); the API validator is authoritative. */
export const STAFF_FIELD_LIMITS = Object.freeze({
  name: 100, email: 255, phone: 30, passwordMin: 8, passwordMax: 40, address: 200, city: 100, zip: 20,
} as const)

/** The photo of a staff member: PNG or JPEG, at most 1 MB (`SetupLimits.StaffPhotoMaxBytes`). */
export const STAFF_FILE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'] } as const)

/** The id of the United States in `dbo.Country`, whose zip code is 5 digits or ZIP+4 (`SetupLimits.UnitedStatesCountryId`). */
export const STAFF_UNITED_STATES_COUNTRY_ID = 1

const PHONE_PATTERN = /^[0-9+()\-.\s]+$/
const PASSWORD_PATTERN = /^(?=.*[A-Z])(?=.*[a-z])(?=.*\d)(?=.*[^A-Za-z\d]).+$/
const ZIP_UNITED_STATES_PATTERN = /^\d{5}(-\d{4})?$/

export const STAFF_MESSAGES = Object.freeze({
  firstNameRequired: 'First Name Is Required.',
  lastNameRequired: 'Last Name Is Required.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email.',
  contactEmailInvalid: 'Enter A Valid Contact Email.',
  phoneInvalid: 'Enter A Valid Phone Number.',
  passwordMismatch: 'Password And Confirm Password Must Match.',
  passwordInvalid: 'Password Must Be 8 To 40 Characters With An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  roleRequired: 'Role Is Required.',
  startRequired: 'Start Date Is Required.',
  endBeforeStart: 'End Date Cannot Be Before The Start Date.',
  birthInFuture: 'Date Of Birth Cannot Be In The Future.',
  countryRequired: 'Country Is Required.',
  stateRequired: 'State Is Required.',
  zipInvalid: 'Zip Code Must Be 5 Digits Or In The Format Of ZIP+4.',
} as const)

/** The Add / Edit Staff form. `today` is the date a date of birth may not pass; the zip code follows the format of the country (United States: 5 digits or ZIP+4). */
export const staffSchema = (today: string) => z.object({
  prefixId: z.string(),
  firstName: z.string().trim().min(1, STAFF_MESSAGES.firstNameRequired).max(STAFF_FIELD_LIMITS.name),
  middleName: z.string().trim().max(STAFF_FIELD_LIMITS.name),
  lastName: z.string().trim().min(1, STAFF_MESSAGES.lastNameRequired).max(STAFF_FIELD_LIMITS.name),
  gender: z.string(),
  dateOfBirth: z.string().refine((value) => value === '' || value <= today, STAFF_MESSAGES.birthInFuture),
  phone: z.string().trim().max(STAFF_FIELD_LIMITS.phone).refine((value) => value === '' || PHONE_PATTERN.test(value), STAFF_MESSAGES.phoneInvalid),
  contactEmail: z.string().trim().max(STAFF_FIELD_LIMITS.email).refine((value) => value === '' || z.email().safeParse(value).success, STAFF_MESSAGES.contactEmailInvalid),
  addressLine1: z.string().trim().max(STAFF_FIELD_LIMITS.address),
  addressLine2: z.string().trim().max(STAFF_FIELD_LIMITS.address),
  city: z.string().trim().max(STAFF_FIELD_LIMITS.city),
  countryId: z.string().min(1, STAFF_MESSAGES.countryRequired),
  stateId: z.string().min(1, STAFF_MESSAGES.stateRequired),
  zipCode: z.string().trim().max(STAFF_FIELD_LIMITS.zip),
  mailingSameAsAddress: z.boolean(),
  mailingAddressLine1: z.string().trim().max(STAFF_FIELD_LIMITS.address),
  mailingAddressLine2: z.string().trim().max(STAFF_FIELD_LIMITS.address),
  mailingCity: z.string().trim().max(STAFF_FIELD_LIMITS.city),
  mailingCountryId: z.string(),
  mailingStateId: z.string(),
  mailingZipCode: z.string().trim().max(STAFF_FIELD_LIMITS.zip),
  email: z.string().trim().min(1, STAFF_MESSAGES.emailRequired).max(STAFF_FIELD_LIMITS.email).pipe(z.email(STAFF_MESSAGES.emailInvalid)),
  password: z.string().refine((value) => value === '' || (value.length >= STAFF_FIELD_LIMITS.passwordMin && value.length <= STAFF_FIELD_LIMITS.passwordMax && PASSWORD_PATTERN.test(value)), STAFF_MESSAGES.passwordInvalid),
  confirmPassword: z.string(),
  roleId: z.string().min(1, STAFF_MESSAGES.roleRequired),
  groups: z.array(z.string()),
  isActive: z.boolean(),
  startDate: z.string().min(1, STAFF_MESSAGES.startRequired),
  endDate: z.string(),
})
  .refine((values) => values.password === values.confirmPassword, { path: ['confirmPassword'], message: STAFF_MESSAGES.passwordMismatch })
  .refine((values) => values.endDate === '' || values.startDate === '' || values.endDate >= values.startDate, { path: ['endDate'], message: STAFF_MESSAGES.endBeforeStart })
  .refine((values) => values.mailingSameAsAddress || values.mailingCountryId !== '', { path: ['mailingCountryId'], message: STAFF_MESSAGES.countryRequired })
  .refine((values) => values.mailingSameAsAddress || values.mailingStateId !== '', { path: ['mailingStateId'], message: STAFF_MESSAGES.stateRequired })
  .refine((values) => values.zipCode === '' || values.countryId !== String(STAFF_UNITED_STATES_COUNTRY_ID) || ZIP_UNITED_STATES_PATTERN.test(values.zipCode), { path: ['zipCode'], message: STAFF_MESSAGES.zipInvalid })
  .refine((values) => values.mailingSameAsAddress || values.mailingZipCode === '' || values.mailingCountryId !== String(STAFF_UNITED_STATES_COUNTRY_ID) || ZIP_UNITED_STATES_PATTERN.test(values.mailingZipCode), { path: ['mailingZipCode'], message: STAFF_MESSAGES.zipInvalid })
