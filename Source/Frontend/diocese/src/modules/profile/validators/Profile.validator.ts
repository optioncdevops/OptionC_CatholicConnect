import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'

/** The column sizes and rules of the API validators (`ProfileLimits`, `Diocese.Person`; `ChangePasswordDTOValidator`). */
export const PROFILE_FIELD_LIMITS = Object.freeze({ phone: 20, address: 255, city: 100, zip: 10, passwordMin: 8, passwordMax: 40 } as const)

/** The photo rules of the API (`ProfilePhotoDTOValidator`): PNG or JPEG, at most 1 MB. */
export const PROFILE_FILE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'] } as const)

/** The signature rules of the API (the same image rules as the pastor signature, `DioceseImageDTOValidator`): PNG or JPEG, at most 1 MB. */
export const PROFILE_SIGNATURE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'] } as const)

/** The texts of the form rules (the same as the API validators, `DioceseMessageCatalog`). */
export const PROFILE_MESSAGES = Object.freeze({
  mobileRequired: 'Mobile Number Is Required.',
  mobileInvalid: 'Enter A Mobile Number As (999) 999-9999.',
  address1Required: 'Address Line 1 Is Required.',
  addressTooLong: 'Address Is Too Long.',
  cityRequired: 'City Is Required.',
  cityTooLong: 'City Is Too Long.',
  countryRequired: 'Country Is Required.',
  stateRequired: 'State Is Required.',
  zipRequired: 'Zip Code Is Required.',
  zipInvalid: 'Enter A Valid Zip Code.',
  mailingAddress1Required: 'Mailing Address Line 1 Is Required.',
  mailingCityRequired: 'Mailing City Is Required.',
  mailingCountryRequired: 'Mailing Country Is Required.',
  mailingStateRequired: 'Mailing State Is Required.',
  mailingZipRequired: 'Mailing Zip Code Is Required.',
  photoType: 'An Image Must Be A PNG Or JPEG Image.',
  photoSize: 'A Photo Must Be 1 MB Or Smaller.',
  signatureType: 'Signature Must Be A PNG Or JPEG Image.',
  signatureSize: 'Signature Must Be 1 MB Or Smaller.',
  currentPasswordRequired: 'Current Password Is Required.',
  currentPasswordTooLong: 'Current Password Is Too Long.',
  newPasswordRequired: 'New Password Is Required.',
  newPasswordTooShort: `New Password Must Be At Least ${String(PROFILE_FIELD_LIMITS.passwordMin)} Characters.`,
  newPasswordTooLong: 'New Password Is Too Long.',
  newPasswordWeak: 'New Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  confirmPasswordRequired: 'Confirm Password Is Required.',
  confirmPasswordMismatch: 'New Password And Confirm Password Do Not Match.',
} as const)

/** The hint of the change password card. */
export const PROFILE_PASSWORD_HINT = `Use ${String(PROFILE_FIELD_LIMITS.passwordMin)} to ${String(PROFILE_FIELD_LIMITS.passwordMax)} characters with an upper-case letter, a lower-case letter, a digit and a special character.`

/** The mobile mask of the Pastors, Staff and Profile forms and of the API: `(999) 999-9999`. */
const MOBILE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/
/** The zip code of the API for every country: `12345` or `12345-6789`. */
const ZIP_PATTERN = /^\d{5}(-\d{4})?$/
const PASSWORD_UPPER = /[A-Z]/
const PASSWORD_LOWER = /[a-z]/
const PASSWORD_DIGIT = /\d/
const PASSWORD_SPECIAL = /[^A-Za-z\d]/

/** The extension of a file name in lower case, without the dot (`''` when there is none). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with a photo file (wrong type, or larger than the limit), or `undefined` when it is acceptable. */
export const validatePhoto = (file: File): string | undefined => {
  const allowed: readonly string[] = PROFILE_FILE_LIMITS.extensions
  if (!allowed.includes(extensionOf(file.name))) return PROFILE_MESSAGES.photoType
  if (file.size > megabytesToBytes(PROFILE_FILE_LIMITS.maxSizeMb)) return PROFILE_MESSAGES.photoSize
  return undefined
}

/** The problem with a signature file (wrong type, or larger than the limit), or `undefined` when it is acceptable. The API checks the content too. */
export const validateSignature = (file: File): string | undefined => {
  const allowed: readonly string[] = PROFILE_SIGNATURE_LIMITS.extensions
  if (!allowed.includes(extensionOf(file.name))) return PROFILE_MESSAGES.signatureType
  if (file.size > megabytesToBytes(PROFILE_SIGNATURE_LIMITS.maxSizeMb)) return PROFILE_MESSAGES.signatureSize
  return undefined
}

/**
 * The schema of the Contact Details dialog: a preview of the API validator with the same texts. `stateRequired(countryId)` says whether the chosen
 * country has states (from the options the API sent); the server checks the country and state pair again (422). The mailing fields are checked
 * only when the mailing address is not the same as the address.
 */
export const contactSchema = (stateRequired: (countryId: string) => boolean) =>
  z
    .object({
      mobile: z.string().trim().min(1, PROFILE_MESSAGES.mobileRequired).max(PROFILE_FIELD_LIMITS.phone, PROFILE_MESSAGES.mobileInvalid).regex(MOBILE_PATTERN, PROFILE_MESSAGES.mobileInvalid),
      addressLine1: z.string().trim().min(1, PROFILE_MESSAGES.address1Required).max(PROFILE_FIELD_LIMITS.address, PROFILE_MESSAGES.addressTooLong),
      addressLine2: z.string().trim().max(PROFILE_FIELD_LIMITS.address, PROFILE_MESSAGES.addressTooLong),
      city: z.string().trim().min(1, PROFILE_MESSAGES.cityRequired).max(PROFILE_FIELD_LIMITS.city, PROFILE_MESSAGES.cityTooLong),
      stateId: z.string(),
      zipCode: z.string().trim().min(1, PROFILE_MESSAGES.zipRequired).max(PROFILE_FIELD_LIMITS.zip, PROFILE_MESSAGES.zipInvalid).regex(ZIP_PATTERN, PROFILE_MESSAGES.zipInvalid),
      countryId: z.string().min(1, PROFILE_MESSAGES.countryRequired),
      mailingSameAsAddress: z.boolean(),
      mailingAddressLine1: z.string().trim().max(PROFILE_FIELD_LIMITS.address, PROFILE_MESSAGES.addressTooLong),
      mailingAddressLine2: z.string().trim().max(PROFILE_FIELD_LIMITS.address, PROFILE_MESSAGES.addressTooLong),
      mailingCity: z.string().trim().max(PROFILE_FIELD_LIMITS.city, PROFILE_MESSAGES.cityTooLong),
      mailingStateId: z.string(),
      mailingZipCode: z.string().trim().max(PROFILE_FIELD_LIMITS.zip, PROFILE_MESSAGES.zipInvalid),
      mailingCountryId: z.string(),
    })
    .superRefine((v, ctx) => {
      if (v.countryId !== '' && stateRequired(v.countryId) && v.stateId === '') ctx.addIssue({ code: 'custom', path: ['stateId'], message: PROFILE_MESSAGES.stateRequired })
      if (v.mailingSameAsAddress) return
      if (v.mailingAddressLine1 === '') ctx.addIssue({ code: 'custom', path: ['mailingAddressLine1'], message: PROFILE_MESSAGES.mailingAddress1Required })
      if (v.mailingCity === '') ctx.addIssue({ code: 'custom', path: ['mailingCity'], message: PROFILE_MESSAGES.mailingCityRequired })
      if (v.mailingCountryId === '') ctx.addIssue({ code: 'custom', path: ['mailingCountryId'], message: PROFILE_MESSAGES.mailingCountryRequired })
      else if (stateRequired(v.mailingCountryId) && v.mailingStateId === '') ctx.addIssue({ code: 'custom', path: ['mailingStateId'], message: PROFILE_MESSAGES.mailingStateRequired })
      if (v.mailingZipCode === '') ctx.addIssue({ code: 'custom', path: ['mailingZipCode'], message: PROFILE_MESSAGES.mailingZipRequired })
      else if (!ZIP_PATTERN.test(v.mailingZipCode)) ctx.addIssue({ code: 'custom', path: ['mailingZipCode'], message: PROFILE_MESSAGES.zipInvalid })
    })

/** The schema of the change password form: the current password, the new one with the policy, and the new one again. */
export const changePasswordSchema = z
  .object({
    currentPassword: z.string().min(1, PROFILE_MESSAGES.currentPasswordRequired).max(PROFILE_FIELD_LIMITS.passwordMax, PROFILE_MESSAGES.currentPasswordTooLong),
    newPassword: z
      .string()
      .min(1, PROFILE_MESSAGES.newPasswordRequired)
      .min(PROFILE_FIELD_LIMITS.passwordMin, PROFILE_MESSAGES.newPasswordTooShort)
      .max(PROFILE_FIELD_LIMITS.passwordMax, PROFILE_MESSAGES.newPasswordTooLong)
      .refine((value) => PASSWORD_UPPER.test(value) && PASSWORD_LOWER.test(value) && PASSWORD_DIGIT.test(value) && PASSWORD_SPECIAL.test(value), PROFILE_MESSAGES.newPasswordWeak),
    confirmPassword: z.string().min(1, PROFILE_MESSAGES.confirmPasswordRequired),
  })
  .superRefine((values, ctx) => {
    if (values.confirmPassword !== '' && values.confirmPassword !== values.newPassword) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: PROFILE_MESSAGES.confirmPasswordMismatch })
  })
