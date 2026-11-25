import { z } from 'zod'
import { EMAIL_MAX_LENGTH, emailField } from '@app/utilities/email'
import { PASSWORD_LIMITS, PASSWORD_MESSAGES } from '@app/utilities/passwordRule'

/**
 * The limits of the sign-in form: the e-mail column size of `dbo.UserDetails` and the password maximum of the Donor API (`AuthenticationLimits`,
 * 50 characters as the legacy `change-password.js`). The strength rule applies when a password is set, not at sign-in. The API is authoritative.
 */
export const SIGN_IN_FIELD_LIMITS = Object.freeze({ email: EMAIL_MAX_LENGTH, passwordMax: PASSWORD_LIMITS.max } as const)

/** The texts of the organisation chooser (the e-mail and password texts are the shared rules', the API's own). */
export const SIGN_IN_MESSAGES = Object.freeze({
  organizationRequired: 'Organization Is Required.',
} as const)

/** The schema of the sign-in form. */
export const signInSchema = z.object({
  email: emailField(),
  password: z.string().min(1, PASSWORD_MESSAGES.required).max(SIGN_IN_FIELD_LIMITS.passwordMax, PASSWORD_MESSAGES.tooLong),
})

/** The schema of the organisation chooser: one organisation of the list the API sent. */
export const selectOrganizationSchema = (organizationIds: readonly string[]) =>
  z.object({
    organizationId: z.string().min(1, SIGN_IN_MESSAGES.organizationRequired).refine((value) => organizationIds.includes(value), SIGN_IN_MESSAGES.organizationRequired),
  })
