/** The number of digits of a US phone number (`5551234567`). */
export const PHONE_DIGITS = 10

/** The length of a whole phone number in the mask `(###) ###-####` (`(555) 123-4567`). */
export const PHONE_MASK_LENGTH = 14

const NON_DIGITS = /\D/g

/** The digits of a phone text, at most 10 (`'(555) 123-4567'` becomes `'5551234567'`); `''` for `null`, `undefined`, blank or a text without digits. */
export const toPhoneDigits = (text: string | null | undefined): string => (text ?? '').replace(NON_DIGITS, '').slice(0, PHONE_DIGITS)

/**
 * The digits of a phone text in the mask `(###) ###-####`, as far as they go, so the mask grows while a person types (`'555'` becomes `'(555'`,
 * `'5551234'` becomes `'(555) 123-4'`, `'5551234567'` becomes `'(555) 123-4567'`); `''` when there are no digits.
 */
export const formatPhoneMask = (text: string | null | undefined): string => {
  const digits = toPhoneDigits(text)
  if (digits.length === 0) return ''
  if (digits.length <= 3) return `(${digits}`
  if (digits.length <= 6) return `(${digits.slice(0, 3)}) ${digits.slice(3)}`
  return `(${digits.slice(0, 3)}) ${digits.slice(3, 6)}-${digits.slice(6)}`
}

/**
 * A stored phone number for reading: a text of exactly 10 digits in the mask `(###) ###-####` (`'5551234567'` becomes `'(555) 123-4567'`),
 * any other text as it is, trimmed (`'12345'` stays `'12345'`); `''` for `null`, `undefined` or blank (legacy lists format only a 10-digit number).
 */
export const formatPhoneDisplay = (text: string | null | undefined): string => {
  const trimmed = text?.trim() ?? ''
  return /^\d{10}$/.test(trimmed) ? formatPhoneMask(trimmed) : trimmed
}
