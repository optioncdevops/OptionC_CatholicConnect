/**
 * How a text field restricts and shapes what the person types: a US phone `(999) 999-9999`, a US zip code `12345` or `12345-6789`, digits only
 * (a code such as a check number), a whole number (`integer`: digits only, a quantity) or an amount (`money`: digits, one dot, at most two decimals).
 */
export type InputFormat = 'phone' | 'zip' | 'digits' | 'integer' | 'money'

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

/** Shapes a typed or pasted text as a US zip code while it is typed: only the first nine digits count, a hyphen after the fifth. */
export const formatUsZip = (text: string | null | undefined): string => {
  const digits = digitsOnly(text).slice(0, 9)
  return digits.length > 5 ? `${digits.slice(0, 5)}-${digits.slice(5)}` : digits
}

/** Shapes a typed or pasted text as an amount while it is typed: digits and the first dot only, at most two digits after it (`'1a2.345'` becomes `'12.34'`). */
export const formatMoneyInput = (text: string | null | undefined): string => {
  const cleaned = (text ?? '').replace(/[^\d.]/g, '')
  const dot = cleaned.indexOf('.')
  if (dot < 0) return cleaned
  return `${cleaned.slice(0, dot)}.${cleaned.slice(dot + 1).replace(/\./g, '').slice(0, 2)}`
}

/** Applies the format of a field to a typed text. */
export const applyInputFormat = (format: InputFormat, text: string | null | undefined): string => {
  if (format === 'phone') return formatUsPhone(text)
  if (format === 'zip') return formatUsZip(text)
  if (format === 'money') return formatMoneyInput(text)
  return digitsOnly(text)
}

/** True when the format keeps a number in the form (`integer`, `money`) rather than the text. */
export const isNumericInputFormat = (format: InputFormat | undefined): boolean => format === 'integer' || format === 'money'

/** The keypad a format opens on a phone: a decimal keypad for an amount, a numeric one for every other format. */
export const inputModeOf = (format: InputFormat): 'decimal' | 'numeric' => (format === 'money' ? 'decimal' : 'numeric')
