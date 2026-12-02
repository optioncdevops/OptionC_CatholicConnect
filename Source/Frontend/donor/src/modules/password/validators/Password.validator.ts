import { z } from 'zod'
import { EMAIL_MAX_LENGTH, emailField } from '@app/utilities/email'
import { PASSWORD_LIMITS, confirmPasswordProblem, passwordProblem } from '@app/utilities/passwordRule'

/**
 * The limits of the Donor API validators (`AuthenticationLimits`, as the legacy `change-password.js`): the e-mail column size of `dbo.UserDetails`
 * and the shared password rule (8 to 50 characters). The API is authoritative.
 */
export const PASSWORD_FIELD_LIMITS = Object.freeze({ email: EMAIL_MAX_LENGTH, passwordMax: PASSWORD_LIMITS.max } as const)

/** The texts of the password forms that are not the shared password rule's: the API's own texts. */
export const PASSWORD_FORM_MESSAGES = Object.freeze({
  currentPasswordRequired: 'Current Password Is Required.',
  currentPasswordTooLong: `Current Password Must Be At Most ${String(PASSWORD_LIMITS.max)} Characters.`,
  newPasswordRequired: 'New Password Is Required.',
} as const)

/** The new password and its confirmation, checked with the shared rule. */
const newPasswordPair = <T extends { newPassword: string; confirmPassword: string }>(values: T, ctx: z.RefinementCtx) => {
  const problem = passwordProblem(values.newPassword, PASSWORD_FORM_MESSAGES.newPasswordRequired)
  if (problem) ctx.addIssue({ code: 'custom', path: ['newPassword'], message: problem })
  const confirmProblem = confirmPasswordProblem(values.confirmPassword, values.newPassword)
  if (confirmProblem) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: confirmProblem })
}

/** The schema of the forgot password form: one e-mail address. */
export const forgotPasswordSchema = z.object({ email: emailField() })

/** The schema of the reset password form: the new password with the policy, and the new password again. */
export const resetPasswordSchema = z.object({ newPassword: z.string().trim(), confirmPassword: z.string().trim() }).superRefine(newPasswordPair)

/** The schema of the change password form: the current password, the new one with the policy, and the new one again. */
export const changePasswordSchema = z
  .object({
    currentPassword: z.string().trim().min(1, PASSWORD_FORM_MESSAGES.currentPasswordRequired).max(PASSWORD_LIMITS.max, PASSWORD_FORM_MESSAGES.currentPasswordTooLong),
    newPassword: z.string().trim(),
    confirmPassword: z.string().trim(),
  })
  .superRefine(newPasswordPair)
