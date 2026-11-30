import { z } from 'zod'

/** The column sizes of dbo.UserDetails on optionccom_ed and the password rule (`UserLimits` of the Event API); the API validator is authoritative. */
export const USER_FIELD_LIMITS = Object.freeze({
  name: 50,
  email: 50,
  phone: 20,
  phoneDigitsMin: 10,
  phoneDigitsMax: 15,
  passwordMin: 8,
  passwordMax: 40,
} as const)

/** The texts of the form rules: the same as the API validators (`UserBaseDTOValidator`, `UserDTOValidator`, `UserPasswordDTOValidator`). */
export const USER_MESSAGES = Object.freeze({
  firstNameRequired: 'First Name Is Required And Must Be At Most 50 Characters.',
  lastNameRequired: 'Last Name Is Required And Must Be At Most 50 Characters.',
  nameInvalid: 'Names Can Contain Letters, Spaces, Apostrophes, Hyphens And Dots Only.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Email Must Be A Valid Email Address Of At Most 50 Characters.',
  phoneInvalid: 'Phone Number Must Have 10 To 15 Digits.',
  passwordRequired: 'Password Is Required.',
  passwordTooShort: 'Password Must Be At Least 8 Characters.',
  passwordTooLong: 'Password Must Be At Most 40 Characters.',
  passwordWeak: 'Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  roleRequired: 'Role Is Required.',
  confirmRequired: 'Confirm Password Is Required.',
  passwordsDoNotMatch: 'Password And Confirm Password Do Not Match.',
} as const)

/** Letters, spaces, apostrophes, hyphens and dots (`UserLimits.NamePattern`). */
const NAME_PATTERN = /^[\p{L} .'-]*$/u
/** The e-mail pattern of the API (`EventLimits.EmailPattern`). */
const EMAIL_PATTERN = /^[A-Za-z0-9._%+-]+@([A-Za-z0-9-]+\.)+[A-Za-z]{2,}$/
/** Digits, spaces, parentheses, hyphens, dots and a leading plus (`UserLimits.PhonePattern`). */
const PHONE_PATTERN = /^\+?[0-9 ().-]+$/
/** A lower-case letter, an upper-case letter, a digit and a character that is none of these (`UserLimits.PasswordPattern`). */
const PASSWORD_PATTERN = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).+$/
const NON_DIGITS = /\D/g

/** True when the text holds 10 to 15 digits. */
const hasPhoneDigits = (phone: string): boolean => {
  const digits = phone.replace(NON_DIGITS, '').length
  return digits >= USER_FIELD_LIMITS.phoneDigitsMin && digits <= USER_FIELD_LIMITS.phoneDigitsMax
}

/** The password rules, with the required message first: a password typed must have 8 to 40 characters and the four character classes. */
const passwordRule = z
  .string()
  .min(1, USER_MESSAGES.passwordRequired)
  .min(USER_FIELD_LIMITS.passwordMin, USER_MESSAGES.passwordTooShort)
  .max(USER_FIELD_LIMITS.passwordMax, USER_MESSAGES.passwordTooLong)
  .regex(PASSWORD_PATTERN, USER_MESSAGES.passwordWeak)

/** The role, name and phone rules shared by the add and the edit form. */
const baseShape = {
  roleId: z.string().min(1, USER_MESSAGES.roleRequired),
  firstName: z.string().trim().min(1, USER_MESSAGES.firstNameRequired).max(USER_FIELD_LIMITS.name, USER_MESSAGES.firstNameRequired).regex(NAME_PATTERN, USER_MESSAGES.nameInvalid),
  lastName: z.string().trim().min(1, USER_MESSAGES.lastNameRequired).max(USER_FIELD_LIMITS.name, USER_MESSAGES.lastNameRequired).regex(NAME_PATTERN, USER_MESSAGES.nameInvalid),
  phone: z
    .string()
    .trim()
    .refine((phone) => phone === '' || (phone.length <= USER_FIELD_LIMITS.phone && PHONE_PATTERN.test(phone) && hasPhoneDigits(phone)), USER_MESSAGES.phoneInvalid),
}

/**
 * Form rules of the user form, a preview of the API validators with the same texts. An add (`isNew`) also needs the e-mail, the password and its confirmation; an edit
 * has the name and the phone only (the e-mail and the password are not part of an edit).
 */
export const userSchema = (isNew: boolean) =>
  z
    .object({
      ...baseShape,
      email: isNew
        ? z.string().trim().min(1, USER_MESSAGES.emailRequired).max(USER_FIELD_LIMITS.email, USER_MESSAGES.emailInvalid).regex(EMAIL_PATTERN, USER_MESSAGES.emailInvalid)
        : z.string(),
      password: isNew ? passwordRule : z.string(),
      confirmPassword: isNew ? z.string().min(1, USER_MESSAGES.confirmRequired) : z.string(),
    })
    .refine((values) => !isNew || values.password === values.confirmPassword || values.confirmPassword === '', { path: ['confirmPassword'], message: USER_MESSAGES.passwordsDoNotMatch })

/** Form rules of the Set Password dialog: the password rule and a matching confirmation. */
export const passwordSchema = z
  .object({
    password: passwordRule,
    confirmPassword: z.string().min(1, USER_MESSAGES.confirmRequired),
  })
  .refine((values) => values.password === values.confirmPassword || values.confirmPassword === '', { path: ['confirmPassword'], message: USER_MESSAGES.passwordsDoNotMatch })
