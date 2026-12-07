import { z } from 'zod'

/** The column sizes of Event.Participant and the password rules (`ParticipantLimits`, `AuthenticationLimits` of the Event API); the API validator is authoritative. */
export const ACCOUNT_FIELD_LIMITS = Object.freeze({
  email: 255,
  passwordMin: 8,
  passwordMax: 40,
  name: 50,
  phone: 20,
  address: 100,
  city: 50,
  zipCode: 10,
  code: 6,
  captchaAnswer: 10,
} as const)

/** The genders of the API as the form holds them (text): 1 Male, 2 Female, 3 Other. */
export const ACCOUNT_GENDERS = Object.freeze({ male: '1', female: '2', other: '3' } as const)

/** The texts of the form rules: the same as the API validators (`ParticipantSignUpDTOValidator`, `SignInDTOValidator`, `ChangePasswordDTOValidator`, `VerifyEmailDTOValidator`). */
export const ACCOUNT_MESSAGES = Object.freeze({
  emailRequired: 'Email is required.',
  emailInvalid: 'Email must be a valid email address of at most 255 characters.',
  passwordRequired: 'Password is required.',
  passwordTooShort: 'Password must be at least 8 characters.',
  passwordTooLong: 'Password is too long.',
  passwordWeak: 'Password must contain an upper-case letter, a lower-case letter, a digit and a special character.',
  passwordsDoNotMatch: 'Password and confirm password do not match.',
  currentPasswordRequired: 'Current password is required.',
  newPasswordRequired: 'New password is required.',
  newPasswordTooShort: 'New password must be at least 8 characters.',
  newPasswordWeak: 'New password must contain an upper-case letter, a lower-case letter, a digit and a special character.',
  newPasswordsDoNotMatch: 'New password and confirm password do not match.',
  newPasswordSameAsCurrent: 'New password must be different from the current password.',
  firstNameRequired: 'First name is required.',
  firstNameTooLong: 'First name must be at most 50 characters.',
  nameInvalid: 'First name, middle name and last name can only contain letters, spaces, apostrophes, hyphens and periods.',
  middleNameTooLong: 'Middle name must be at most 50 characters.',
  lastNameRequired: 'Last name is required.',
  lastNameTooLong: 'Last name must be at most 50 characters.',
  dateOfBirthInvalid: 'Date of birth must be a date in the past.',
  genderInvalid: 'Gender must be male, female or other.',
  phoneRequired: 'Phone number is required.',
  phoneTooLong: 'Phone number must be at most 20 characters.',
  phoneInvalid: 'Enter a phone number as (999) 999-9999.',
  addressRequired: 'Address line 1 is required.',
  addressTooLong: 'An address line must be at most 100 characters.',
  cityRequired: 'City is required.',
  cityTooLong: 'City must be at most 50 characters.',
  zipCodeRequired: 'Zip code is required.',
  zipCodeTooLong: 'Zip code must be at most 10 characters.',
  zipCodeInvalid: 'Enter a valid zip code.',
  codeRequired: 'Verification code is required.',
  captchaRequired: 'Type the characters of the image.',
  codeInvalid: 'Verification code must be six digits.',
} as const)

const EMAIL_PATTERN = /^[A-Za-z0-9._%+-]+@([A-Za-z0-9-]+\.)+[A-Za-z]{2,}$/
const PASSWORD_PATTERN = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).+$/
const NAME_PATTERN = /^[\p{L}\p{M} '\-.]+$/u
const DATE_PATTERN = /^\d{4}-\d{2}-\d{2}$/
const CODE_PATTERN = /^\d{6}$/
/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/
/** A US zip code as the form shapes it while it is typed: `12345` or `12345-6789`. */
const ZIP_PATTERN = /^\d{5}(-\d{4})?$/

const emailRule = z.string().trim().min(1, ACCOUNT_MESSAGES.emailRequired).max(ACCOUNT_FIELD_LIMITS.email, ACCOUNT_MESSAGES.emailInvalid).regex(EMAIL_PATTERN, ACCOUNT_MESSAGES.emailInvalid)

/** Form rules of the sign-in form (the API answers the same text for an unknown e-mail and a wrong password). */
export const signInSchema = z.object({
  email: emailRule,
  password: z.string().min(1, ACCOUNT_MESSAGES.passwordRequired).max(ACCOUNT_FIELD_LIMITS.passwordMax, ACCOUNT_MESSAGES.passwordTooLong),
})

/**
 * Form rules of the sign-up form, a preview of the API validator with the same texts. `today` is today's date (`yyyy-MM-dd`, from the shared
 * converter): a date of birth must be before it. The captcha answer (the characters of the image) must be typed. The API also refuses an e-mail that already has an account.
 */
export const signUpSchema = (today: string) =>
  z
    .object({
      email: emailRule,
      password: z.string().min(1, ACCOUNT_MESSAGES.passwordRequired).min(ACCOUNT_FIELD_LIMITS.passwordMin, ACCOUNT_MESSAGES.passwordTooShort).max(ACCOUNT_FIELD_LIMITS.passwordMax, ACCOUNT_MESSAGES.passwordTooLong).regex(PASSWORD_PATTERN, ACCOUNT_MESSAGES.passwordWeak),
      confirmPassword: z.string(),
      firstName: z.string().trim().min(1, ACCOUNT_MESSAGES.firstNameRequired).max(ACCOUNT_FIELD_LIMITS.name, ACCOUNT_MESSAGES.firstNameTooLong).regex(NAME_PATTERN, ACCOUNT_MESSAGES.nameInvalid),
      middleName: z.string().trim().max(ACCOUNT_FIELD_LIMITS.name, ACCOUNT_MESSAGES.middleNameTooLong).refine((value) => value === '' || NAME_PATTERN.test(value), ACCOUNT_MESSAGES.nameInvalid),
      lastName: z.string().trim().min(1, ACCOUNT_MESSAGES.lastNameRequired).max(ACCOUNT_FIELD_LIMITS.name, ACCOUNT_MESSAGES.lastNameTooLong).regex(NAME_PATTERN, ACCOUNT_MESSAGES.nameInvalid),
      dateOfBirth: z.string().refine((value) => value === '' || (DATE_PATTERN.test(value) && value < today), ACCOUNT_MESSAGES.dateOfBirthInvalid),
      gender: z.string().refine((value) => value === '' || Object.values(ACCOUNT_GENDERS).some((code) => code === value), ACCOUNT_MESSAGES.genderInvalid),
      phone: z.string().trim().max(ACCOUNT_FIELD_LIMITS.phone, ACCOUNT_MESSAGES.phoneTooLong).refine((value) => value === '' || PHONE_PATTERN.test(value), ACCOUNT_MESSAGES.phoneInvalid),
      addressLine1: z.string().trim().max(ACCOUNT_FIELD_LIMITS.address, ACCOUNT_MESSAGES.addressTooLong),
      addressLine2: z.string().trim().max(ACCOUNT_FIELD_LIMITS.address, ACCOUNT_MESSAGES.addressTooLong),
      city: z.string().trim().max(ACCOUNT_FIELD_LIMITS.city, ACCOUNT_MESSAGES.cityTooLong),
      countryId: z.string(),
      stateId: z.string(),
      zipCode: z.string().trim().max(ACCOUNT_FIELD_LIMITS.zipCode, ACCOUNT_MESSAGES.zipCodeTooLong).refine((value) => value === '' || ZIP_PATTERN.test(value), ACCOUNT_MESSAGES.zipCodeInvalid),
      captchaAnswer: z.string().trim().min(1, ACCOUNT_MESSAGES.captchaRequired).max(ACCOUNT_FIELD_LIMITS.captchaAnswer, ACCOUNT_MESSAGES.captchaRequired),
    })
    .refine((v) => v.confirmPassword === v.password, { path: ['confirmPassword'], message: ACCOUNT_MESSAGES.passwordsDoNotMatch })

/** Form rules of the change password form (the API checks the current password). */
export const changePasswordSchema = z
  .object({
    currentPassword: z.string().min(1, ACCOUNT_MESSAGES.currentPasswordRequired).max(ACCOUNT_FIELD_LIMITS.passwordMax, ACCOUNT_MESSAGES.passwordTooLong),
    newPassword: z.string().min(1, ACCOUNT_MESSAGES.newPasswordRequired).min(ACCOUNT_FIELD_LIMITS.passwordMin, ACCOUNT_MESSAGES.newPasswordTooShort).max(ACCOUNT_FIELD_LIMITS.passwordMax, ACCOUNT_MESSAGES.passwordTooLong).regex(PASSWORD_PATTERN, ACCOUNT_MESSAGES.newPasswordWeak),
    confirmPassword: z.string(),
  })
  .refine((v) => v.confirmPassword === v.newPassword, { path: ['confirmPassword'], message: ACCOUNT_MESSAGES.newPasswordsDoNotMatch })
  .refine((v) => v.newPassword !== v.currentPassword, { path: ['newPassword'], message: ACCOUNT_MESSAGES.newPasswordSameAsCurrent })

/** Form rules of the verify e-mail form: six digits. */
export const verifyEmailSchema = z.object({
  code: z.string().trim().min(1, ACCOUNT_MESSAGES.codeRequired).regex(CODE_PATTERN, ACCOUNT_MESSAGES.codeInvalid),
})
