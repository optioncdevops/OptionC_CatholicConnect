import { z } from 'zod'

/** The password rules of `ChangePasswordDTOValidator` (8 to 40 characters); the API validator is authoritative. */
export const PROFILE_FIELD_LIMITS = Object.freeze({ passwordMin: 8, passwordMax: 40 } as const)

/**
 * The texts of the change password form: Title Case sentences that name the field, the same as the API's. A new password equal to the
 * current one is refused by the API (422), so there is no rule for it here.
 */
export const PROFILE_MESSAGES = Object.freeze({
  currentPasswordRequired: 'Current Password Is Required.',
  currentPasswordTooLong: 'Current Password Is Too Long.',
  newPasswordRequired: 'New Password Is Required.',
  newPasswordTooShort: `New Password Must Be At Least ${String(PROFILE_FIELD_LIMITS.passwordMin)} Characters.`,
  newPasswordTooLong: 'New Password Is Too Long.',
  newPasswordWeak: 'New Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  confirmPasswordRequired: 'Confirm Password Is Required.',
  confirmPasswordMismatch: 'New Password And Confirm Password Do Not Match.',
} as const)

/** The hint of the change password card. */
export const PROFILE_PASSWORD_HINT = `Use ${String(PROFILE_FIELD_LIMITS.passwordMin)} to ${String(PROFILE_FIELD_LIMITS.passwordMax)} characters with an upper-case letter, a lower-case letter, a digit and a special character.`

const PASSWORD_UPPER = /[A-Z]/
const PASSWORD_LOWER = /[a-z]/
const PASSWORD_DIGIT = /\d/
const PASSWORD_SPECIAL = /[^A-Za-z\d]/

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
