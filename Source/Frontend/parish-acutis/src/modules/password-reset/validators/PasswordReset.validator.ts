import { z } from 'zod'

/** The limits of the API validators (`ForgotPasswordDTOValidator`, `ResetPasswordDTOValidator`): the e-mail column size and the password rules (8 to 40 characters); the API is authoritative. */
export const PASSWORD_RESET_FIELD_LIMITS = Object.freeze({ email: 255, passwordMin: 8, passwordMax: 40 } as const)

/** The texts of the two forms: Title Case sentences that name the field (the same words as the change password form). */
export const PASSWORD_RESET_MESSAGES = Object.freeze({
  emailRequired: 'Email Is Required.',
  emailTooLong: 'Email Is Too Long.',
  emailInvalid: 'Enter A Valid Email Address.',
  newPasswordRequired: 'New Password Is Required.',
  newPasswordTooShort: `New Password Must Be At Least ${String(PASSWORD_RESET_FIELD_LIMITS.passwordMin)} Characters.`,
  newPasswordTooLong: 'New Password Is Too Long.',
  newPasswordWeak: 'New Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  confirmPasswordRequired: 'Confirm Password Is Required.',
  confirmPasswordMismatch: 'New Password And Confirm Password Do Not Match.',
} as const)

/** The hint of the reset password form. */
export const PASSWORD_RESET_HINT = `Use ${String(PASSWORD_RESET_FIELD_LIMITS.passwordMin)} to ${String(PASSWORD_RESET_FIELD_LIMITS.passwordMax)} characters with an upper-case letter, a lower-case letter, a digit and a special character.`

const PASSWORD_UPPER = /[A-Z]/
const PASSWORD_LOWER = /[a-z]/
const PASSWORD_DIGIT = /\d/
const PASSWORD_SPECIAL = /[^A-Za-z\d]/

/** The schema of the forgot password form: one e-mail address. */
export const forgotPasswordSchema = z.object({
  email: z.string().trim().min(1, PASSWORD_RESET_MESSAGES.emailRequired).max(PASSWORD_RESET_FIELD_LIMITS.email, PASSWORD_RESET_MESSAGES.emailTooLong).pipe(z.email(PASSWORD_RESET_MESSAGES.emailInvalid)),
})

/** The schema of the reset password form: the new password with the policy, and the new password again. */
export const resetPasswordSchema = z
  .object({
    newPassword: z
      .string()
      .min(1, PASSWORD_RESET_MESSAGES.newPasswordRequired)
      .min(PASSWORD_RESET_FIELD_LIMITS.passwordMin, PASSWORD_RESET_MESSAGES.newPasswordTooShort)
      .max(PASSWORD_RESET_FIELD_LIMITS.passwordMax, PASSWORD_RESET_MESSAGES.newPasswordTooLong)
      .refine((value) => PASSWORD_UPPER.test(value) && PASSWORD_LOWER.test(value) && PASSWORD_DIGIT.test(value) && PASSWORD_SPECIAL.test(value), PASSWORD_RESET_MESSAGES.newPasswordWeak),
    confirmPassword: z.string().min(1, PASSWORD_RESET_MESSAGES.confirmPasswordRequired),
  })
  .superRefine((values, ctx) => {
    if (values.confirmPassword !== '' && values.confirmPassword !== values.newPassword) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: PASSWORD_RESET_MESSAGES.confirmPasswordMismatch })
  })
