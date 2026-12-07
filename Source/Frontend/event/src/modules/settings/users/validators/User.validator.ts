import { z } from 'zod'

/** The column sizes of dbo.UserDetails on optionccom_ed and the password rule (`UserLimits` of the Event API); the API validator is authoritative. */
export const USER_FIELD_LIMITS = Object.freeze({
  name: 50,
  email: 50,
  phone: 20,
  passwordMin: 8,
  passwordMax: 40,
} as const)

/** The texts of the form rules: the same as the API validators (`UserBaseDTOValidator`, `UserDTOValidator`, `UserPasswordDTOValidator`). */
export const USER_MESSAGES = Object.freeze({
  firstNameRequired: 'First name is required and must be at most 50 characters.',
  lastNameRequired: 'Last name is required and must be at most 50 characters.',
  nameInvalid: 'Names can contain letters, spaces, apostrophes, hyphens and dots only.',
  emailRequired: 'Email is required.',
  emailInvalid: 'Email must be a valid email address of at most 50 characters.',
  phoneInvalid: 'Enter a phone number as (999) 999-9999.',
  passwordRequired: 'Password is required.',
  passwordTooShort: 'Password must be at least 8 characters.',
  passwordTooLong: 'Password must be at most 40 characters.',
  passwordWeak: 'Password must contain an upper-case letter, a lower-case letter, a digit and a special character.',
  roleRequired: 'Role is required.',
  confirmRequired: 'Confirm password is required.',
  passwordsDoNotMatch: 'Password and confirm password do not match.',
} as const)

/** The hint under a password field: the rule of the password pattern in words. */
export const PASSWORD_HINT = 'Use 8 to 40 characters with an upper-case letter, a lower-case letter, a digit and a special character.'

/** Letters, spaces, apostrophes, hyphens and dots (`UserLimits.NamePattern`). */
const NAME_PATTERN = /^[\p{L} .'-]*$/u
/** The e-mail pattern of the API (`EventLimits.EmailPattern`). */
const EMAIL_PATTERN = /^[A-Za-z0-9._%+-]+@([A-Za-z0-9-]+\.)+[A-Za-z]{2,}$/
/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/
/** A lower-case letter, an upper-case letter, a digit and a character that is none of these (`UserLimits.PasswordPattern`). */
const PASSWORD_PATTERN = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).+$/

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
    .refine((phone) => phone === '' || (phone.length <= USER_FIELD_LIMITS.phone && PHONE_PATTERN.test(phone)), USER_MESSAGES.phoneInvalid),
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
