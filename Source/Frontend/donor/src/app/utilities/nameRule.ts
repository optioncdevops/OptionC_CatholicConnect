/**
 * The rule of a person's First Name and Last Name and of a City in the Donor app: the legacy `.txtOnly` rule, which blocks digits only
 * (owner, 2026-11-25: "do what legacy does"), so `St. Louis`, `O'Brien` and `Mary-Ann` pass and `John2` does not. The same pattern and texts
 * as the Donor API's validators; an empty value passes (the required rule is separate). The API validator is authoritative.
 */
export const NO_DIGITS_PATTERN = /^[^0-9]*$/

/** The texts of the no-digits rule: the API's own texts. */
export const NAME_RULE_MESSAGES = Object.freeze({
  firstName: 'First Name Cannot Contain Numbers.',
  lastName: 'Last Name Cannot Contain Numbers.',
  city: 'City Cannot Contain Numbers.',
} as const)

/** True when the text has no digit (an empty text passes). */
export const hasNoDigits = (text: string): boolean => NO_DIGITS_PATTERN.test(text.trim())
