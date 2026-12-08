import { z } from 'zod'

/**
 * The limits of the password forms (JP0b): the e-mail of `AuthenticationLimits.EmailMaxLength` (dbo.UserDetails.Email) and the password rule of the parish
 * site, whose password this is (`dbo.UserDetails`; the Parish and Diocese sign-in validators: 8 to 40 characters, the nvarchar(40) password parameters).
 * The API validator is authoritative.
 */
export const SIGN_IN_FIELD_LIMITS = Object.freeze({ email: 255, passwordMin: 8, passwordMax: 40 } as const)

/** A new password needs a lower-case letter, an upper-case letter, a digit and a character that is none of these (`AuthenticationLimits.PasswordPattern` of Parish and Diocese). */
const PASSWORD_PATTERN = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).+$/

/** The texts of the password forms: the texts of `JobPortalMessageCatalog` (sentence case, backend rule 0.27), the limits taken from `SIGN_IN_FIELD_LIMITS`. */
export const SIGN_IN_MESSAGES = Object.freeze({
  emailRequired: 'E-mail is required.',
  emailInvalid: 'Enter a valid e-mail address.',
  emailTooLong: `E-mail must be at most ${String(SIGN_IN_FIELD_LIMITS.email)} characters.`,
  passwordRequired: 'Password is required.',
  passwordTooLong: `Password must be at most ${String(SIGN_IN_FIELD_LIMITS.passwordMax)} characters.`,
  newPasswordRequired: 'New password is required.',
  newPasswordTooShort: `New password must be at least ${String(SIGN_IN_FIELD_LIMITS.passwordMin)} characters.`,
  newPasswordWeak: 'New password must contain an upper-case letter, a lower-case letter, a digit and a special character.',
  passwordsDoNotMatch: 'New password and confirm password do not match.',
  resetLinkIncomplete: 'The reset link is not complete. Open the link of the e-mail again.',
} as const)

/** The help text of the New Password field, built from the limits. */
export const NEW_PASSWORD_HINT = `${String(SIGN_IN_FIELD_LIMITS.passwordMin)} to ${String(SIGN_IN_FIELD_LIMITS.passwordMax)} characters with an upper-case letter, a lower-case letter, a digit and a special character.`

/** An e-mail: required first, then the length and the format. */
const emailField = z
  .string()
  .trim()
  .min(1, SIGN_IN_MESSAGES.emailRequired)
  .max(SIGN_IN_FIELD_LIMITS.email, SIGN_IN_MESSAGES.emailTooLong)
  .refine((value) => z.email().safeParse(value).success, SIGN_IN_MESSAGES.emailInvalid)

/**
 * The schema of the sign-in form. The password is only required and capped: the strength rule applies when a password is set, so an older password still
 * signs in. It is not trimmed: it is sent exactly as typed.
 */
export const signInSchema = z.object({
  email: emailField,
  password: z.string().min(1, SIGN_IN_MESSAGES.passwordRequired).max(SIGN_IN_FIELD_LIMITS.passwordMax, SIGN_IN_MESSAGES.passwordTooLong),
})

/** The schema of the Forgot Password form: one e-mail address. */
export const forgotPasswordSchema = z.object({ email: emailField })

/** The schema of the Reset Password form: the new password with the rule of the parish site, then the same password again. */
export const resetPasswordSchema = z
  .object({
    newPassword: z
      .string()
      .min(1, SIGN_IN_MESSAGES.newPasswordRequired)
      .min(SIGN_IN_FIELD_LIMITS.passwordMin, SIGN_IN_MESSAGES.newPasswordTooShort)
      .max(SIGN_IN_FIELD_LIMITS.passwordMax, SIGN_IN_MESSAGES.passwordTooLong)
      .regex(PASSWORD_PATTERN, SIGN_IN_MESSAGES.newPasswordWeak),
    confirmPassword: z.string(),
  })
  .refine((values) => values.confirmPassword === values.newPassword, { path: ['confirmPassword'], message: SIGN_IN_MESSAGES.passwordsDoNotMatch })

/** The one-time code of a CFR launch: present and not blank (the API checks it with CFR and is authoritative). */
export const launchCodeSchema = z.string().trim().min(1)

/** True when the launch address carries a code worth sending to the API. */
export const isLaunchCode = (code: string | null): code is string => launchCodeSchema.safeParse(code).success
