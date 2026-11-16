import { z } from 'zod'

/**
 * The limits of the sign-in form: the e-mail column size of `dbo.UserDetails` and the password maximum of the Donor API (`AuthenticationLimits`,
 * 50 characters as the legacy `change-password.js`). The strength rule applies when a password is set, not at sign-in. The API is authoritative.
 */
export const SIGN_IN_FIELD_LIMITS = Object.freeze({ email: 50, passwordMax: 50 } as const)

/** The texts of the sign-in form and the organisation chooser: Title Case sentences that name the field. */
export const SIGN_IN_MESSAGES = Object.freeze({
  emailRequired: 'Email Is Required.',
  emailTooLong: 'Email Is Too Long.',
  emailInvalid: 'Enter A Valid Email Address.',
  passwordRequired: 'Password Is Required.',
  passwordTooLong: 'Password Is Too Long.',
  organizationRequired: 'Organization Is Required.',
} as const)

/** The schema of the sign-in form. */
export const signInSchema = z.object({
  email: z.string().trim().min(1, SIGN_IN_MESSAGES.emailRequired).max(SIGN_IN_FIELD_LIMITS.email, SIGN_IN_MESSAGES.emailTooLong).pipe(z.email(SIGN_IN_MESSAGES.emailInvalid)),
  password: z.string().min(1, SIGN_IN_MESSAGES.passwordRequired).max(SIGN_IN_FIELD_LIMITS.passwordMax, SIGN_IN_MESSAGES.passwordTooLong),
})

/** The schema of the organisation chooser: one organisation of the list the API sent. */
export const selectOrganizationSchema = (organizationIds: readonly string[]) =>
  z.object({
    organizationId: z.string().min(1, SIGN_IN_MESSAGES.organizationRequired).refine((value) => organizationIds.includes(value), SIGN_IN_MESSAGES.organizationRequired),
  })
