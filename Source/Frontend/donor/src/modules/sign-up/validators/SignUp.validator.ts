import { z } from 'zod'
import type { CheckEmailStatus } from '../types/SignUp.types'

/**
 * The limits of the sign-up forms: the e-mail and name columns of `dbo.UserDetails` and the password rule of the Donor API (`AuthenticationLimits`,
 * 8 to 50 characters, as the legacy `change-password.js`). The API validator is authoritative.
 */
export const SIGN_UP_FIELD_LIMITS = Object.freeze({ email: 50, firstName: 50, lastName: 50, passwordMin: 8, passwordMax: 50 } as const)

/** The special characters a password must contain one of; with letters and digits they are the only characters allowed. */
export const SIGN_UP_SPECIAL_CHARACTERS = '!@#$%&'

/** The texts of the sign-up forms: Title Case sentences that name the field. */
export const SIGN_UP_MESSAGES = Object.freeze({
  organizationRequired: 'Organization Is Required.',
  emailRequired: 'Email Is Required.',
  emailTooLong: 'Email Is Too Long.',
  emailInvalid: 'Enter A Valid Email Address.',
  firstNameRequired: 'First Name Is Required.',
  firstNameTooLong: 'First Name Is Too Long.',
  lastNameRequired: 'Last Name Is Required.',
  lastNameTooLong: 'Last Name Is Too Long.',
  passwordRequired: 'Password Is Required.',
  passwordTooShort: `Password Must Be At Least ${String(SIGN_UP_FIELD_LIMITS.passwordMin)} Characters.`,
  passwordTooLong: `Password Must Be At Most ${String(SIGN_UP_FIELD_LIMITS.passwordMax)} Characters.`,
  passwordWeak: `Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And One Of ${SIGN_UP_SPECIAL_CHARACTERS}.`,
  passwordCharacters: `Password May Contain Only Letters, Digits And ${SIGN_UP_SPECIAL_CHARACTERS}.`,
  existingPasswordTooLong: 'Password Is Too Long.',
  confirmPasswordRequired: 'Confirm Password Is Required.',
  confirmPasswordMismatch: 'Password And Confirm Password Do Not Match.',
} as const)

/** The hint of the password of a new account. */
export const SIGN_UP_PASSWORD_HINT = `Use ${String(SIGN_UP_FIELD_LIMITS.passwordMin)} to ${String(SIGN_UP_FIELD_LIMITS.passwordMax)} characters with an upper-case letter, a lower-case letter, a digit and one of ${SIGN_UP_SPECIAL_CHARACTERS}.`

const PASSWORD_UPPER = /[A-Z]/
const PASSWORD_LOWER = /[a-z]/
const PASSWORD_DIGIT = /\d/
const PASSWORD_SPECIAL = /[!@#$%&]/
const PASSWORD_ALLOWED = /^[A-Za-z0-9!@#$%&]*$/

/** The schema of the first step: an organisation of the list and an e-mail address. */
export const checkEmailSchema = (organizationIds: readonly string[]) =>
  z.object({
    organizationId: z.string().min(1, SIGN_UP_MESSAGES.organizationRequired).refine((value) => organizationIds.includes(value), SIGN_UP_MESSAGES.organizationRequired),
    email: z.string().trim().min(1, SIGN_UP_MESSAGES.emailRequired).max(SIGN_UP_FIELD_LIMITS.email, SIGN_UP_MESSAGES.emailTooLong).pipe(z.email(SIGN_UP_MESSAGES.emailInvalid)),
  })

const newAccountSchema = z
  .object({
    firstName: z.string().trim().min(1, SIGN_UP_MESSAGES.firstNameRequired).max(SIGN_UP_FIELD_LIMITS.firstName, SIGN_UP_MESSAGES.firstNameTooLong),
    lastName: z.string().trim().min(1, SIGN_UP_MESSAGES.lastNameRequired).max(SIGN_UP_FIELD_LIMITS.lastName, SIGN_UP_MESSAGES.lastNameTooLong),
    password: z
      .string()
      .min(1, SIGN_UP_MESSAGES.passwordRequired)
      .min(SIGN_UP_FIELD_LIMITS.passwordMin, SIGN_UP_MESSAGES.passwordTooShort)
      .max(SIGN_UP_FIELD_LIMITS.passwordMax, SIGN_UP_MESSAGES.passwordTooLong)
      .refine((value) => PASSWORD_ALLOWED.test(value), SIGN_UP_MESSAGES.passwordCharacters)
      .refine((value) => PASSWORD_UPPER.test(value) && PASSWORD_LOWER.test(value) && PASSWORD_DIGIT.test(value) && PASSWORD_SPECIAL.test(value), SIGN_UP_MESSAGES.passwordWeak),
    confirmPassword: z.string().min(1, SIGN_UP_MESSAGES.confirmPasswordRequired),
  })
  .superRefine((values, ctx) => {
    if (values.confirmPassword !== '' && values.confirmPassword !== values.password) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: SIGN_UP_MESSAGES.confirmPasswordMismatch })
  })

/** An existing account proves itself with its current password only (no strength rule: it was set before; the names are not asked). */
const existingAccountSchema = z.object({
  firstName: z.string(),
  lastName: z.string(),
  password: z.string().min(1, SIGN_UP_MESSAGES.passwordRequired).max(SIGN_UP_FIELD_LIMITS.passwordMax, SIGN_UP_MESSAGES.existingPasswordTooLong),
  confirmPassword: z.string(),
})

/** The schema of the second step: a new account gives its name and a new password twice, an existing account its password. */
export const signUpSchema = (status: CheckEmailStatus) => (status === 'Existing' ? existingAccountSchema : newAccountSchema)
