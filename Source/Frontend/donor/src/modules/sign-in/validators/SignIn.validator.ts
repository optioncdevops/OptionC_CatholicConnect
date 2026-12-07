import { z } from 'zod'
import { EMAIL_MAX_LENGTH, EMAIL_PATTERN } from '@app/utilities/email'
import { PASSWORD_LIMITS } from '@app/utilities/passwordRule'

/**
 * The limits of the sign-in form: the e-mail column size of `dbo.UserDetails` and the password maximum of the Donor API (`AuthenticationLimits`,
 * 50 characters as the legacy `change-password.js`). The strength rule applies when a password is set, not at sign-in. The API is authoritative.
 */
export const SIGN_IN_FIELD_LIMITS = Object.freeze({ email: EMAIL_MAX_LENGTH, passwordMax: PASSWORD_LIMITS.max } as const)

/** The texts of the sign-in form and the organisation chooser: sentence-case messages that name the field (owner request 2026-11-25, the sign-in pages only); the limits and the e-mail pattern are the shared rules'. */
export const SIGN_IN_MESSAGES = Object.freeze({
  emailRequired: 'Email is required.',
  emailTooLong: 'Email is too long.',
  emailInvalid: 'Enter a valid email address.',
  passwordRequired: 'Password is required.',
  passwordTooLong: 'Password is too long.',
  organizationRequired: 'Organization is required.',
} as const)

/** The schema of the sign-in form. */
export const signInSchema = z.object({
  email: z.string().trim().min(1, SIGN_IN_MESSAGES.emailRequired).max(SIGN_IN_FIELD_LIMITS.email, SIGN_IN_MESSAGES.emailTooLong).regex(EMAIL_PATTERN, SIGN_IN_MESSAGES.emailInvalid),
  password: z.string().trim().min(1, SIGN_IN_MESSAGES.passwordRequired).max(SIGN_IN_FIELD_LIMITS.passwordMax, SIGN_IN_MESSAGES.passwordTooLong),
})

/** The schema of the organisation chooser: one organisation of the list the API sent. */
export const selectOrganizationSchema = (organizationIds: readonly string[]) =>
  z.object({
    organizationId: z.string().min(1, SIGN_IN_MESSAGES.organizationRequired).refine((value) => organizationIds.includes(value), SIGN_IN_MESSAGES.organizationRequired),
  })
