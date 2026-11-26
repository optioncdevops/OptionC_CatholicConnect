import { z } from 'zod'
import { EMAIL_MAX_LENGTH, emailField } from '@app/utilities/email'
import { NAME_RULE_MESSAGES, hasNoDigits } from '@app/utilities/nameRule'
import { PASSWORD_LIMITS, PASSWORD_MESSAGES, confirmPasswordProblem, passwordProblem } from '@app/utilities/passwordRule'
import { PHONE_DIGITS } from '@app/utilities/phoneFormat'
import type { CheckEmailStatus } from '../types/SignUp.types'

/**
 * The limits of the sign-up forms: the e-mail, name and phone columns of `dbo.UserDetails` and the shared password rule of the Donor API
 * (`AuthenticationLimits`, 8 to 50 characters, as the legacy `change-password.js`). The API validator is authoritative.
 */
export const SIGN_UP_FIELD_LIMITS = Object.freeze({ email: EMAIL_MAX_LENGTH, firstName: 50, lastName: 50, phoneDigits: PHONE_DIGITS, passwordMax: PASSWORD_LIMITS.max } as const)

/** The texts of the sign-up forms: the API's own texts, Title Case sentences that name the field (e-mail and password texts are the shared rules'). */
export const SIGN_UP_MESSAGES = Object.freeze({
  organizationRequired: 'Organization Is Required.',
  firstNameRequired: 'First Name Is Required.',
  firstNameTooLong: `First Name Must Be At Most ${String(SIGN_UP_FIELD_LIMITS.firstName)} Characters.`,
  lastNameRequired: 'Last Name Is Required.',
  lastNameTooLong: `Last Name Must Be At Most ${String(SIGN_UP_FIELD_LIMITS.lastName)} Characters.`,
  phoneRequired: 'Phone Number Is Required.',
  phoneInvalid: `Phone Number Must Be ${String(SIGN_UP_FIELD_LIMITS.phoneDigits)} Digits.`,
} as const)

const TEN_DIGITS = /^\d{10}$/

/** The schema of the first step: an organisation of the list and an e-mail address. */
export const checkEmailSchema = (organizationIds: readonly string[]) =>
  z.object({
    organizationId: z.string().min(1, SIGN_UP_MESSAGES.organizationRequired).refine((value) => organizationIds.includes(value), SIGN_UP_MESSAGES.organizationRequired),
    email: emailField(),
  })

const newAccountSchema = z
  .object({
    firstName: z.string().trim().min(1, SIGN_UP_MESSAGES.firstNameRequired).max(SIGN_UP_FIELD_LIMITS.firstName, SIGN_UP_MESSAGES.firstNameTooLong).refine(hasNoDigits, NAME_RULE_MESSAGES.firstName),
    lastName: z.string().trim().min(1, SIGN_UP_MESSAGES.lastNameRequired).max(SIGN_UP_FIELD_LIMITS.lastName, SIGN_UP_MESSAGES.lastNameTooLong).refine(hasNoDigits, NAME_RULE_MESSAGES.lastName),
    phoneNumber: z.string().min(1, SIGN_UP_MESSAGES.phoneRequired).regex(TEN_DIGITS, SIGN_UP_MESSAGES.phoneInvalid),
    password: z.string(),
    confirmPassword: z.string(),
  })
  .superRefine((values, ctx) => {
    const problem = passwordProblem(values.password)
    if (problem) ctx.addIssue({ code: 'custom', path: ['password'], message: problem })
    const confirmProblem = confirmPasswordProblem(values.confirmPassword, values.password)
    if (confirmProblem) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: confirmProblem })
  })

/** An existing account proves itself with its current password only (no strength rule: it was set before; the names and phone are not asked). */
const existingAccountSchema = z.object({
  firstName: z.string(),
  lastName: z.string(),
  phoneNumber: z.string(),
  password: z.string().min(1, PASSWORD_MESSAGES.required).max(PASSWORD_LIMITS.max, PASSWORD_MESSAGES.tooLong),
  confirmPassword: z.string(),
})

/** The schema of the second step: a new account gives its name, phone number and a new password twice, an existing account its password. */
export const signUpSchema = (status: CheckEmailStatus) => (status === 'Existing' ? existingAccountSchema : newAccountSchema)
