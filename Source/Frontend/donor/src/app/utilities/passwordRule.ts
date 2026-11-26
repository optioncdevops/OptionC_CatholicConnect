/**
 * The one rule of a new password in the Donor app (sign-up, change, reset, Add Donor, Set Password, Add Organization), the same as the Donor API's
 * validators (`AuthenticationLimits`, as the legacy `change-password.js`): 8 to 50 characters with an upper-case letter, a lower-case letter, a
 * number and one of `!@#$%&`; any other character is allowed (owner decision 2026-11-25: no character whitelist). The API is authoritative.
 */
export const PASSWORD_LIMITS = Object.freeze({ min: 8, max: 50 } as const)

/** The special characters a new password must contain one of. */
export const PASSWORD_SPECIAL_CHARACTERS = '!@#$%&'

/** The texts of the password rule: the API's own texts. */
export const PASSWORD_MESSAGES = Object.freeze({
  required: 'Password Is Required.',
  tooShort: `Password Must Be At Least ${String(PASSWORD_LIMITS.min)} Characters.`,
  tooLong: `Password Must Be At Most ${String(PASSWORD_LIMITS.max)} Characters.`,
  weak: `Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Number And One Of ${PASSWORD_SPECIAL_CHARACTERS}.`,
  confirmRequired: 'Confirm Password Is Required.',
  confirmMismatch: 'Password And Confirm Password Do Not Match.',
} as const)

/** The hint under every new-password field. */
export const PASSWORD_HINT = `Use ${String(PASSWORD_LIMITS.min)} to ${String(PASSWORD_LIMITS.max)} characters with an upper-case letter, a lower-case letter, a number and one of ${PASSWORD_SPECIAL_CHARACTERS}.`

const PASSWORD_UPPER = /[A-Z]/
const PASSWORD_LOWER = /[a-z]/
const PASSWORD_DIGIT = /\d/
const PASSWORD_SPECIAL = /[!@#$%&]/

/** The problem with a new password (required, length, strength), or `undefined` when it is acceptable. `requiredMessage` names the field when it is not "Password". */
export const passwordProblem = (password: string, requiredMessage: string = PASSWORD_MESSAGES.required): string | undefined => {
  if (password === '') return requiredMessage
  if (password.length < PASSWORD_LIMITS.min) return PASSWORD_MESSAGES.tooShort
  if (password.length > PASSWORD_LIMITS.max) return PASSWORD_MESSAGES.tooLong
  if (!(PASSWORD_UPPER.test(password) && PASSWORD_LOWER.test(password) && PASSWORD_DIGIT.test(password) && PASSWORD_SPECIAL.test(password))) return PASSWORD_MESSAGES.weak
  return undefined
}

/** The problem with the confirmation of a new password (required, equal), or `undefined` when it matches. */
export const confirmPasswordProblem = (confirmPassword: string, password: string): string | undefined => {
  if (confirmPassword === '') return PASSWORD_MESSAGES.confirmRequired
  return confirmPassword === password ? undefined : PASSWORD_MESSAGES.confirmMismatch
}
