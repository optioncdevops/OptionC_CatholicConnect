import { z } from 'zod'

/**
 * The limits of My Profile and Change Password: the name and e-mail columns of `dbo.UserDetails` and the password rules of Source/Database/README.md rules 9
 * to 11 (8 to 40 characters); the API validators (`ProfileDTOValidator`, `ChangePasswordDTOValidator`) are authoritative.
 */
export const PROFILE_FIELD_LIMITS = Object.freeze({ firstName: 100, lastName: 100, email: 255, passwordMin: 8, passwordMax: 40 } as const)

/** The texts of the forms: Title Case sentences that name the field (the same texts as the API where it has one). */
export const PROFILE_MESSAGES = Object.freeze({
  firstNameRequired: 'First Name Is Required.',
  firstNameTooLong: `First Name Must Be At Most ${String(PROFILE_FIELD_LIMITS.firstName)} Characters.`,
  lastNameRequired: 'Last Name Is Required.',
  lastNameTooLong: `Last Name Must Be At Most ${String(PROFILE_FIELD_LIMITS.lastName)} Characters.`,
  currentPasswordRequired: 'Current Password Is Required.',
  currentPasswordTooLong: 'Current Password Is Too Long.',
  newPasswordRequired: 'New Password Is Required.',
  newPasswordTooShort: `New Password Must Be At Least ${String(PROFILE_FIELD_LIMITS.passwordMin)} Characters.`,
  newPasswordTooLong: `New Password Must Be At Most ${String(PROFILE_FIELD_LIMITS.passwordMax)} Characters.`,
  newPasswordWeak: 'New Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  confirmPasswordRequired: 'Confirm Password Is Required.',
  confirmPasswordMismatch: 'New Password And Confirm Password Do Not Match.',
} as const)

/** The hint of the change password form. */
export const PROFILE_PASSWORD_HINT = `Use ${String(PROFILE_FIELD_LIMITS.passwordMin)} to ${String(PROFILE_FIELD_LIMITS.passwordMax)} characters with an upper-case letter, a lower-case letter, a digit and a special character.`

const PASSWORD_UPPER = /[A-Z]/
const PASSWORD_LOWER = /[a-z]/
const PASSWORD_DIGIT = /\d/
const PASSWORD_SPECIAL = /[^A-Za-z\d]/

/** The My Profile form: first and last name (the e-mail is read only and not checked). */
export const profileSchema = z.object({
  firstName: z.string().trim().min(1, PROFILE_MESSAGES.firstNameRequired).max(PROFILE_FIELD_LIMITS.firstName, PROFILE_MESSAGES.firstNameTooLong),
  lastName: z.string().trim().min(1, PROFILE_MESSAGES.lastNameRequired).max(PROFILE_FIELD_LIMITS.lastName, PROFILE_MESSAGES.lastNameTooLong),
  email: z.string(),
})

/** The change password form: the current password, the new one with the policy, and the new one again. */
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
