import { z } from 'zod'

/**
 * The limits of the Donor API validators (`AuthenticationLimits`, as the legacy `change-password.js`): the e-mail column size of `dbo.UserDetails`
 * and a password of 8 to 50 characters. The API is authoritative.
 */
export const PASSWORD_FIELD_LIMITS = Object.freeze({ email: 50, passwordMin: 8, passwordMax: 50 } as const)

/** The special characters a password must contain one of; with letters and digits they are the only characters allowed. */
export const PASSWORD_SPECIAL_CHARACTERS = '!@#$%&'

/** The texts of the password forms: Title Case sentences that name the field. */
export const PASSWORD_MESSAGES = Object.freeze({
  emailRequired: 'Email Is Required.',
  emailTooLong: 'Email Is Too Long.',
  emailInvalid: 'Enter A Valid Email Address.',
  currentPasswordRequired: 'Current Password Is Required.',
  currentPasswordTooLong: 'Current Password Is Too Long.',
  newPasswordRequired: 'New Password Is Required.',
  newPasswordTooShort: `New Password Must Be At Least ${String(PASSWORD_FIELD_LIMITS.passwordMin)} Characters.`,
  newPasswordTooLong: `New Password Must Be At Most ${String(PASSWORD_FIELD_LIMITS.passwordMax)} Characters.`,
  newPasswordWeak: `New Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And One Of ${PASSWORD_SPECIAL_CHARACTERS}.`,
  newPasswordCharacters: `New Password May Contain Only Letters, Digits And ${PASSWORD_SPECIAL_CHARACTERS}.`,
  confirmPasswordRequired: 'Confirm Password Is Required.',
  confirmPasswordMismatch: 'New Password And Confirm Password Do Not Match.',
} as const)

/** The hint of a new password field. */
export const PASSWORD_HINT = `Use ${String(PASSWORD_FIELD_LIMITS.passwordMin)} to ${String(PASSWORD_FIELD_LIMITS.passwordMax)} characters with an upper-case letter, a lower-case letter, a digit and one of ${PASSWORD_SPECIAL_CHARACTERS}.`

const PASSWORD_UPPER = /[A-Z]/
const PASSWORD_LOWER = /[a-z]/
const PASSWORD_DIGIT = /\d/
const PASSWORD_SPECIAL = /[!@#$%&]/
const PASSWORD_ALLOWED = /^[A-Za-z0-9!@#$%&]*$/

/** The rule of a new password. */
const newPassword = z
  .string()
  .min(1, PASSWORD_MESSAGES.newPasswordRequired)
  .min(PASSWORD_FIELD_LIMITS.passwordMin, PASSWORD_MESSAGES.newPasswordTooShort)
  .max(PASSWORD_FIELD_LIMITS.passwordMax, PASSWORD_MESSAGES.newPasswordTooLong)
  .refine((value) => PASSWORD_ALLOWED.test(value), PASSWORD_MESSAGES.newPasswordCharacters)
  .refine((value) => PASSWORD_UPPER.test(value) && PASSWORD_LOWER.test(value) && PASSWORD_DIGIT.test(value) && PASSWORD_SPECIAL.test(value), PASSWORD_MESSAGES.newPasswordWeak)

const confirmPassword = z.string().min(1, PASSWORD_MESSAGES.confirmPasswordRequired)

/** The schema of the forgot password form: one e-mail address. */
export const forgotPasswordSchema = z.object({
  email: z.string().trim().min(1, PASSWORD_MESSAGES.emailRequired).max(PASSWORD_FIELD_LIMITS.email, PASSWORD_MESSAGES.emailTooLong).pipe(z.email(PASSWORD_MESSAGES.emailInvalid)),
})

/** The schema of the reset password form: the new password with the policy, and the new password again. */
export const resetPasswordSchema = z
  .object({ newPassword, confirmPassword })
  .superRefine((values, ctx) => {
    if (values.confirmPassword !== '' && values.confirmPassword !== values.newPassword) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: PASSWORD_MESSAGES.confirmPasswordMismatch })
  })

/** The schema of the change password form: the current password, the new one with the policy, and the new one again. */
export const changePasswordSchema = z
  .object({
    currentPassword: z.string().min(1, PASSWORD_MESSAGES.currentPasswordRequired).max(PASSWORD_FIELD_LIMITS.passwordMax, PASSWORD_MESSAGES.currentPasswordTooLong),
    newPassword,
    confirmPassword,
  })
  .superRefine((values, ctx) => {
    if (values.confirmPassword !== '' && values.confirmPassword !== values.newPassword) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: PASSWORD_MESSAGES.confirmPasswordMismatch })
  })
