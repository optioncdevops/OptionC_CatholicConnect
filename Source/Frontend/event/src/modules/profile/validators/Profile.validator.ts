import { z } from 'zod'

/** The rules of the API validator (`ChangePasswordDTOValidator`, `AuthenticationLimits`): 8 to 40 characters with an upper-case letter, a lower-case letter, a digit and a special character. */
export const PROFILE_FIELD_LIMITS = Object.freeze({ passwordMin: 8, passwordMax: 40 } as const)

const PASSWORD_UPPER = /[A-Z]/
const PASSWORD_LOWER = /[a-z]/
const PASSWORD_DIGIT = /\d/
const PASSWORD_SPECIAL = /[^A-Za-z\d]/

/** The texts of the form rules (the same as the API validator). */
export const PROFILE_MESSAGES = Object.freeze({
  currentPasswordRequired: 'Current password is required.',
  currentPasswordTooLong: 'Current password is too long.',
  newPasswordRequired: 'New password is required.',
  newPasswordTooShort: `New password must be at least ${String(PROFILE_FIELD_LIMITS.passwordMin)} characters.`,
  newPasswordTooLong: 'New password is too long.',
  newPasswordWeak: 'New password must contain an upper-case letter, a lower-case letter, a digit and a special character.',
  confirmPasswordRequired: 'Confirm password is required.',
  confirmPasswordMismatch: 'New password and confirm password do not match.',
  newPasswordSameAsCurrent: 'New password must be different from the current password.',
} as const)

/** The hint of the change password card. */

/** One rule of the password policy for the live checklist under the new password field: its text and whether the typed password meets it. */
export interface PasswordRuleCheck {
  id: string
  text: string
  met: boolean
}

/** The rules of the policy checked against the typed new password, in the order of the hint (the same tests as the schema below). */
export const passwordRuleChecks = (value: string): PasswordRuleCheck[] => [
  { id: 'Length', text: `${String(PROFILE_FIELD_LIMITS.passwordMin)} to ${String(PROFILE_FIELD_LIMITS.passwordMax)} characters`, met: value.length >= PROFILE_FIELD_LIMITS.passwordMin && value.length <= PROFILE_FIELD_LIMITS.passwordMax },
  { id: 'Upper', text: 'An upper-case letter', met: PASSWORD_UPPER.test(value) },
  { id: 'Lower', text: 'A lower-case letter', met: PASSWORD_LOWER.test(value) },
  { id: 'Digit', text: 'A digit', met: PASSWORD_DIGIT.test(value) },
  { id: 'Special', text: 'A special character', met: PASSWORD_SPECIAL.test(value) },
]

/** The schema of the change password form: the current password, the new one with the policy, and the new one again. */
export const changePasswordSchema = z
  .object({
    currentPassword: z.string().trim().min(1, PROFILE_MESSAGES.currentPasswordRequired).max(PROFILE_FIELD_LIMITS.passwordMax, PROFILE_MESSAGES.currentPasswordTooLong),
    newPassword: z
      .string()
      .trim()
      .min(1, PROFILE_MESSAGES.newPasswordRequired)
      .min(PROFILE_FIELD_LIMITS.passwordMin, PROFILE_MESSAGES.newPasswordTooShort)
      .max(PROFILE_FIELD_LIMITS.passwordMax, PROFILE_MESSAGES.newPasswordTooLong)
      .refine((value) => PASSWORD_UPPER.test(value) && PASSWORD_LOWER.test(value) && PASSWORD_DIGIT.test(value) && PASSWORD_SPECIAL.test(value), PROFILE_MESSAGES.newPasswordWeak),
    confirmPassword: z.string().trim().min(1, PROFILE_MESSAGES.confirmPasswordRequired),
  })
  .superRefine((values, ctx) => {
    if (values.newPassword !== '' && values.newPassword === values.currentPassword) ctx.addIssue({ code: 'custom', path: ['newPassword'], message: PROFILE_MESSAGES.newPasswordSameAsCurrent })
    if (values.confirmPassword !== '' && values.confirmPassword !== values.newPassword) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: PROFILE_MESSAGES.confirmPasswordMismatch })
  })
