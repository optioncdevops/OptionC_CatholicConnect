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
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Email Must Be A Valid Email Address Of At Most 255 Characters.',
  passwordRequired: 'Password Is Required.',
  passwordTooShort: 'Password Must Be At Least 8 Characters.',
  passwordTooLong: 'Password Is Too Long.',
  passwordWeak: 'Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  passwordsDoNotMatch: 'Password And Confirm Password Do Not Match.',
  currentPasswordRequired: 'Current Password Is Required.',
  newPasswordRequired: 'New Password Is Required.',
  newPasswordTooShort: 'New Password Must Be At Least 8 Characters.',
  newPasswordWeak: 'New Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  newPasswordsDoNotMatch: 'New Password And Confirm Password Do Not Match.',
  firstNameRequired: 'First Name Is Required.',
  firstNameTooLong: 'First Name Must Be At Most 50 Characters.',
  nameInvalid: 'First Name, Middle Name And Last Name Can Only Contain Letters, Spaces, Apostrophes, Hyphens And Periods.',
  middleNameTooLong: 'Middle Name Must Be At Most 50 Characters.',
  lastNameRequired: 'Last Name Is Required.',
  lastNameTooLong: 'Last Name Must Be At Most 50 Characters.',
  dateOfBirthInvalid: 'Date Of Birth Must Be A Date In The Past.',
  genderInvalid: 'Gender Must Be Male, Female Or Other.',
  phoneRequired: 'Phone Number Is Required.',
  phoneTooLong: 'Phone Number Must Be At Most 20 Characters.',
  phoneInvalid: 'Enter A Phone Number As (999) 999-9999.',
  addressRequired: 'Address Line 1 Is Required.',
  addressTooLong: 'An Address Line Must Be At Most 100 Characters.',
  cityRequired: 'City Is Required.',
  cityTooLong: 'City Must Be At Most 50 Characters.',
  zipCodeRequired: 'Zip Code Is Required.',
  zipCodeTooLong: 'Zip Code Must Be At Most 10 Characters.',
  zipCodeInvalid: 'Enter A Valid Zip Code.',
  codeRequired: 'Verification Code Is Required.',
  captchaRequired: 'Type The Characters Of The Image.',
  codeInvalid: 'Verification Code Must Be Six Digits.',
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

/** Form rules of the verify e-mail form: six digits. */
export const verifyEmailSchema = z.object({
  code: z.string().trim().min(1, ACCOUNT_MESSAGES.codeRequired).regex(CODE_PATTERN, ACCOUNT_MESSAGES.codeInvalid),
})
