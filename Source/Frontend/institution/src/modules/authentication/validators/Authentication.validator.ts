import { z } from 'zod'

/**
 * The limits of the portal sign-in, forgot password and set password (the API validators of `Authentication` are authoritative): the e-mail column size of
 * `dbo.UserDetails` and the password rules of Source/Database/README.md rules 9 to 11 (8 to 40 characters with an upper-case letter, a lower-case letter, a
 * digit and a special character).
 */
export const AUTHENTICATION_FIELD_LIMITS = Object.freeze({ email: 255, passwordMin: 8, passwordMax: 40 } as const)

/** The texts of the forms: Title Case sentences that name the field (the same texts as the API where it has one). */
export const AUTHENTICATION_MESSAGES = Object.freeze({
  emailRequired: 'Email Is Required.',
  emailTooLong: 'Email Is Too Long.',
  emailInvalid: 'Enter A Valid Email Address.',
  passwordRequired: 'Password Is Required.',
  passwordTooLong: 'Password Is Too Long.',
  newPasswordRequired: 'New Password Is Required.',
  newPasswordTooShort: `New Password Must Be At Least ${String(AUTHENTICATION_FIELD_LIMITS.passwordMin)} Characters.`,
  newPasswordTooLong: `New Password Must Be At Most ${String(AUTHENTICATION_FIELD_LIMITS.passwordMax)} Characters.`,
  newPasswordWeak: 'New Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  confirmPasswordRequired: 'Confirm Password Is Required.',
  confirmPasswordMismatch: 'New Password And Confirm Password Do Not Match.',
} as const)

/** The hint of the set password form. */
export const AUTHENTICATION_PASSWORD_HINT = `Use ${String(AUTHENTICATION_FIELD_LIMITS.passwordMin)} to ${String(AUTHENTICATION_FIELD_LIMITS.passwordMax)} characters with an upper-case letter, a lower-case letter, a digit and a special character.`

const PASSWORD_UPPER = /[A-Z]/
const PASSWORD_LOWER = /[a-z]/
const PASSWORD_DIGIT = /\d/
const PASSWORD_SPECIAL = /[^A-Za-z\d]/

const emailRule = z
  .string()
  .trim()
  .min(1, AUTHENTICATION_MESSAGES.emailRequired)
  .max(AUTHENTICATION_FIELD_LIMITS.email, AUTHENTICATION_MESSAGES.emailTooLong)
  .pipe(z.email(AUTHENTICATION_MESSAGES.emailInvalid))

/** The sign-in form: the password strength rule applies when a password is set, not at sign-in. */
export const signInSchema = z.object({
  email: emailRule,
  password: z.string().min(1, AUTHENTICATION_MESSAGES.passwordRequired).max(AUTHENTICATION_FIELD_LIMITS.passwordMax, AUTHENTICATION_MESSAGES.passwordTooLong),
})

/** The forgot password form: one e-mail address. */
export const forgotPasswordSchema = z.object({ email: emailRule })

/** The set password form (invitation and forgot password links): the new password with the policy, and the new password again. */
export const setPasswordSchema = z
  .object({
    newPassword: z
      .string()
      .min(1, AUTHENTICATION_MESSAGES.newPasswordRequired)
      .min(AUTHENTICATION_FIELD_LIMITS.passwordMin, AUTHENTICATION_MESSAGES.newPasswordTooShort)
      .max(AUTHENTICATION_FIELD_LIMITS.passwordMax, AUTHENTICATION_MESSAGES.newPasswordTooLong)
      .refine((value) => PASSWORD_UPPER.test(value) && PASSWORD_LOWER.test(value) && PASSWORD_DIGIT.test(value) && PASSWORD_SPECIAL.test(value), AUTHENTICATION_MESSAGES.newPasswordWeak),
    confirmPassword: z.string().min(1, AUTHENTICATION_MESSAGES.confirmPasswordRequired),
  })
  .superRefine((values, ctx) => {
    if (values.confirmPassword !== '' && values.confirmPassword !== values.newPassword) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: AUTHENTICATION_MESSAGES.confirmPasswordMismatch })
  })
