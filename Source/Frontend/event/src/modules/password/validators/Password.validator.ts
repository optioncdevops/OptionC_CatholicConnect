import { z } from 'zod'

/** The limits of the Event API validators (`AuthenticationLimits`): the e-mail size and the password rule (8 to 40 characters). The API is authoritative. */
export const PASSWORD_FIELD_LIMITS = Object.freeze({ email: 254, passwordMin: 8, passwordMax: 40 } as const)

const PASSWORD_UPPER = /[A-Z]/
const PASSWORD_LOWER = /[a-z]/
const PASSWORD_DIGIT = /\d/
const PASSWORD_SPECIAL = /[^A-Za-z\d]/

/** The texts of the password forms: the texts of the API. */
export const PASSWORD_FORM_MESSAGES = Object.freeze({
  emailRequired: 'Email is required.',
  emailInvalid: 'Enter a valid email address.',
  emailTooLong: 'Email is too long.',
  newPasswordRequired: 'Password is required.',
  newPasswordTooShort: `New password must be at least ${String(PASSWORD_FIELD_LIMITS.passwordMin)} characters.`,
  newPasswordTooLong: 'Password is too long.',
  newPasswordWeak: 'New password must contain an upper-case letter, a lower-case letter, a digit and a special character.',
  confirmPasswordMismatch: 'New password and confirm password do not match.',
} as const)

/** The hint under the new password field. */
export const PASSWORD_HINT = `Use ${String(PASSWORD_FIELD_LIMITS.passwordMin)} to ${String(PASSWORD_FIELD_LIMITS.passwordMax)} characters with an upper-case letter, a lower-case letter, a digit and a special character.`

/** The schema of the forgot password form: one e-mail address. */
export const forgotPasswordSchema = z.object({
  email: z.string().trim().min(1, PASSWORD_FORM_MESSAGES.emailRequired).max(PASSWORD_FIELD_LIMITS.email, PASSWORD_FORM_MESSAGES.emailTooLong).pipe(z.email(PASSWORD_FORM_MESSAGES.emailInvalid)),
})

/** The schema of the reset password form: the new password with the policy, and the new password again. */
export const resetPasswordSchema = z
  .object({
    newPassword: z
      .string()
      .trim()
      .min(1, PASSWORD_FORM_MESSAGES.newPasswordRequired)
      .min(PASSWORD_FIELD_LIMITS.passwordMin, PASSWORD_FORM_MESSAGES.newPasswordTooShort)
      .max(PASSWORD_FIELD_LIMITS.passwordMax, PASSWORD_FORM_MESSAGES.newPasswordTooLong)
      .refine((value) => PASSWORD_UPPER.test(value) && PASSWORD_LOWER.test(value) && PASSWORD_DIGIT.test(value) && PASSWORD_SPECIAL.test(value), PASSWORD_FORM_MESSAGES.newPasswordWeak),
    confirmPassword: z.string().trim(),
  })
  .superRefine((values, ctx) => {
    if (values.confirmPassword !== values.newPassword) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: PASSWORD_FORM_MESSAGES.confirmPasswordMismatch })
  })
