import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'

/** The column sizes and rules of the API validators (`ProfileLimits`, `ChangePasswordDTOValidator`); `emailCode` is `ProfileLimits.EmailCodeLength`. */
export const PROFILE_FIELD_LIMITS = Object.freeze({ phone: 20, phoneMinDigits: 10, address: 150, city: 50, zip: 20, passwordMin: 8, passwordMax: 40, email: 255, emailCode: 6 } as const)

/** The seconds before another email change code may be asked for (`ProfileLimits.EmailCodeResendSeconds`; the API refuses an earlier one). */
export const PROFILE_EMAIL_CODE_RESEND_SECONDS = 60

/** The column sizes of Parish.Member the member's own contact update checks (the API's `MemberLimits`); the API is authoritative. */
export const MEMBER_CONTACT_LIMITS = Object.freeze({ phone: 20, email: 255 } as const)

/** The photo rules of the API (`ProfilePhotoDTOValidator`): PNG or JPEG, at most 1 MB. */
export const PROFILE_FILE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'] } as const)

/** The signature rules of the API (the same image rules as the photo): PNG or JPEG, at most 1 MB. */
export const PROFILE_SIGNATURE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'] } as const)

/** The United States is country 1 in the API; its zip code is `12345` or `12345-6789` (other countries: free text). */
export const PROFILE_UNITED_STATES_ID = '1'

/** The texts of the form rules (the same as the API validators). */
export const PROFILE_MESSAGES = Object.freeze({
  mobileRequired: 'Mobile Number Is Required.',
  mobileInvalid: 'Enter A Mobile Number As (999) 999-9999.',
  address1Required: 'Address Line 1 Is Required.',
  addressTooLong: 'An Address Line Must Be 150 Characters Or Fewer.',
  cityRequired: 'City Is Required.',
  cityTooLong: 'City Must Be 50 Characters Or Fewer.',
  countryRequired: 'Country Is Required.',
  stateRequired: 'State Is Required For The Selected Country.',
  zipRequired: 'Zip Code Is Required.',
  zipTooLong: 'Zip Code Must Be 20 Characters Or Fewer.',
  zipInvalidUnitedStates: 'Zip Code Must Be 5 Digits Or In The Format Of ZIP+4.',
  photoType: 'Photo Must Be A PNG Or JPEG Image.',
  photoSize: 'Photo Must Be 1 MB Or Smaller.',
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
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email Address.',
  emailTooLong: 'Email Is Too Long.',
  emailCodeRequired: 'Verification Code Is Required.',
  emailCodeInvalid: 'Verification Code Must Be 6 Digits.',
} as const)

/** The hint of the change password card. */
export const PROFILE_PASSWORD_HINT = `Use ${String(PROFILE_FIELD_LIMITS.passwordMin)} to ${String(PROFILE_FIELD_LIMITS.passwordMax)} characters with an upper-case letter, a lower-case letter, a digit and a special character.`

/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/
const UNITED_STATES_ZIP = /^\d{5}(-\d{4})?$/
const PASSWORD_UPPER = /[A-Z]/
const PASSWORD_LOWER = /[a-z]/
const PASSWORD_DIGIT = /\d/
const PASSWORD_SPECIAL = /[^A-Za-z\d]/
const EMAIL_CODE_PATTERN = /^\d{6}$/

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
 * country has states (from the options the API sent); the server checks the pair again.
 */
export const contactSchema = (stateRequired: (countryId: string) => boolean) =>
  z
    .object({
      mobile: z.string().trim().min(1, PROFILE_MESSAGES.mobileRequired).regex(PHONE_PATTERN, PROFILE_MESSAGES.mobileInvalid),
      mailingAddressLine1: z.string().trim().min(1, PROFILE_MESSAGES.address1Required).max(PROFILE_FIELD_LIMITS.address, PROFILE_MESSAGES.addressTooLong),
      mailingAddressLine2: z.string().trim().max(PROFILE_FIELD_LIMITS.address, PROFILE_MESSAGES.addressTooLong),
      mailingCity: z.string().trim().min(1, PROFILE_MESSAGES.cityRequired).max(PROFILE_FIELD_LIMITS.city, PROFILE_MESSAGES.cityTooLong),
      mailingStateId: z.string(),
      mailingCountryId: z.string().min(1, PROFILE_MESSAGES.countryRequired),
      mailingZipCode: z.string().trim().min(1, PROFILE_MESSAGES.zipRequired).max(PROFILE_FIELD_LIMITS.zip, PROFILE_MESSAGES.zipTooLong),
      isPhysicalSameAsMailing: z.boolean(),
      physicalAddressLine1: z.string().trim().max(PROFILE_FIELD_LIMITS.address, PROFILE_MESSAGES.addressTooLong),
      physicalAddressLine2: z.string().trim().max(PROFILE_FIELD_LIMITS.address, PROFILE_MESSAGES.addressTooLong),
      physicalCity: z.string().trim().max(PROFILE_FIELD_LIMITS.city, PROFILE_MESSAGES.cityTooLong),
      physicalStateId: z.string(),
      physicalCountryId: z.string(),
      physicalZipCode: z.string().trim().max(PROFILE_FIELD_LIMITS.zip, PROFILE_MESSAGES.zipTooLong),
    })
    .superRefine((v, ctx) => {
      if (v.mailingCountryId !== '' && stateRequired(v.mailingCountryId) && v.mailingStateId === '') ctx.addIssue({ code: 'custom', path: ['mailingStateId'], message: PROFILE_MESSAGES.stateRequired })
      if (v.mailingCountryId === PROFILE_UNITED_STATES_ID && v.mailingZipCode !== '' && !UNITED_STATES_ZIP.test(v.mailingZipCode)) ctx.addIssue({ code: 'custom', path: ['mailingZipCode'], message: PROFILE_MESSAGES.zipInvalidUnitedStates })
      if (v.isPhysicalSameAsMailing) return
      if (v.physicalAddressLine1 === '') ctx.addIssue({ code: 'custom', path: ['physicalAddressLine1'], message: PROFILE_MESSAGES.address1Required })
      if (v.physicalCity === '') ctx.addIssue({ code: 'custom', path: ['physicalCity'], message: PROFILE_MESSAGES.cityRequired })
      if (v.physicalCountryId === '') ctx.addIssue({ code: 'custom', path: ['physicalCountryId'], message: PROFILE_MESSAGES.countryRequired })
      else if (stateRequired(v.physicalCountryId) && v.physicalStateId === '') ctx.addIssue({ code: 'custom', path: ['physicalStateId'], message: PROFILE_MESSAGES.stateRequired })
      if (v.physicalZipCode === '') ctx.addIssue({ code: 'custom', path: ['physicalZipCode'], message: PROFILE_MESSAGES.zipRequired })
      else if (v.physicalCountryId === PROFILE_UNITED_STATES_ID && !UNITED_STATES_ZIP.test(v.physicalZipCode)) ctx.addIssue({ code: 'custom', path: ['physicalZipCode'], message: PROFILE_MESSAGES.zipInvalidUnitedStates })
    })

/** The schema of the member's Edit Contact dialog: the mobile number as (999) 999-9999 and an optional e-mail; the server checks both again. */
export const memberContactSchema = z.object({
  mobile: z.string().trim().min(1, PROFILE_MESSAGES.mobileRequired).regex(PHONE_PATTERN, PROFILE_MESSAGES.mobileInvalid),
  email: z.string().trim().refine((value) => value === '' || (value.length <= MEMBER_CONTACT_LIMITS.email && z.email().safeParse(value).success), PROFILE_MESSAGES.emailInvalid),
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

/** The new sign-in email rule (the API's `SendEmailChangeCodeDTOValidator`), checked before Send OTP and again on Save. */
export const changeEmailAddressSchema = z.object({
  email: z.string().trim().min(1, PROFILE_MESSAGES.emailRequired).max(PROFILE_FIELD_LIMITS.email, PROFILE_MESSAGES.emailTooLong).email(PROFILE_MESSAGES.emailInvalid),
})

/** The schema of the Change Email dialog (the API's `ChangeEmailDTOValidator`): the new sign-in email and the six-digit code mailed to it. */
export const changeEmailSchema = changeEmailAddressSchema.extend({
  code: z.string().trim().min(1, PROFILE_MESSAGES.emailCodeRequired).regex(EMAIL_CODE_PATTERN, PROFILE_MESSAGES.emailCodeInvalid),
})

/** The schema of the Change Number dialog (the API's `MobileDTOValidator`): only the mobile number, with the Contact Details rule. */
export const mobileSchema = z.object({
  mobile: z.string().trim().min(1, PROFILE_MESSAGES.mobileRequired).regex(PHONE_PATTERN, PROFILE_MESSAGES.mobileInvalid),
})
