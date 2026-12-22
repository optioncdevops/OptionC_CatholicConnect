/** How a text field restricts and shapes what the person types: a US phone `(999) 999-9999`, a US zip code `12345` or `12345-6789`, or digits only. */
export type InputFormat = 'phone' | 'zip' | 'digits'

/** The digits of a text, in order, with everything else dropped. Blank, `null` and `undefined` give an empty text. */
export const digitsOnly = (text: string | null | undefined): string => (text ?? '').replace(/\D/g, '')

/** Shapes a typed or pasted text as a US phone number while it is typed: only the first ten digits count, shown as `(999) 999-9999`. */
export const formatUsPhone = (text: string | null | undefined): string => {
  const digits = digitsOnly(text).slice(0, 10)
  if (digits.length === 0) return ''
  if (digits.length <= 3) return `(${digits}`
  if (digits.length <= 6) return `(${digits.slice(0, 3)}) ${digits.slice(3)}`
  return `(${digits.slice(0, 3)}) ${digits.slice(3, 6)}-${digits.slice(6)}`
}

/**
 * A stored phone number as it is shown (a view, a list or a form field that is filled from the record): ten digits, or eleven with a leading 1, as `(999) 999-9999`
 * whatever the stored shape (plain digits, dashes, dots, `+1`); any other text (another country, an extension, a short number) as stored, trimmed. Blank gives an empty text.
 */
export const formatPhoneDisplay = (text: string | null | undefined): string => {
  const stored = (text ?? '').trim()
  const digits = digitsOnly(stored)
  if (digits.length === 10) return formatUsPhone(digits)
  if (digits.length === 11 && digits.startsWith('1')) return formatUsPhone(digits.slice(1))
  return stored
}

/** Shapes a typed or pasted text as a US zip code while it is typed: only the first nine digits count, a hyphen after the fifth. */
export const formatUsZip = (text: string | null | undefined): string => {
  const digits = digitsOnly(text).slice(0, 9)
  return digits.length > 5 ? `${digits.slice(0, 5)}-${digits.slice(5)}` : digits
}

/** Applies the format of a field to a typed text. */
export const applyInputFormat = (format: InputFormat, text: string | null | undefined): string => {
  if (format === 'phone') return formatUsPhone(text)
  if (format === 'zip') return formatUsZip(text)
  return digitsOnly(text)
}
