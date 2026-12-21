import { digitsOnly, formatPhoneDisplay } from '@app/utilities/inputFormat'
import { LANDLINE_DEFAULT_COUNTRY_CODE } from '../validators/Diocese.validator'

/*
 * A deanery or a parish keeps its landline in one text column, so the country code travels inside the text: a United States number is stored as the
 * field shows it (`(202) 555-0123`, as before the code existed) and a number of another country as its code, a space and its digits (`+44 2079460018`).
 */

/** A stored landline of another country starts with its code (`+44 2079460018`). */
const STORED_CODE_PATTERN = /^(\+\d{1,4})\s+(.*)$/

/** The landline as it is stored: the number alone for the default country (+1), the code, a space and the digits for any other; empty when there is no number. */
export const landlineText = (code: string, number: string): string => {
  const text = number.trim()
  if (text === '') return ''
  return code === LANDLINE_DEFAULT_COUNTRY_CODE || code === '' ? text : `${code} ${digitsOnly(text)}`
}

/** The code and the number the form shows for a stored landline (see `landlineText`); a text without a code is a number of the default country. */
export const fromStoredLandline = (stored: string | null | undefined): { code: string; number: string } => {
  const match = STORED_CODE_PATTERN.exec((stored ?? '').trim())
  return match ? { code: match[1] ?? LANDLINE_DEFAULT_COUNTRY_CODE, number: digitsOnly(match[2]) } : { code: LANDLINE_DEFAULT_COUNTRY_CODE, number: formatPhoneDisplay(stored) }
}

/** A stored landline as a view or a list shows it: `+44 2079460018` as stored, a United States number as `(202) 555-0123`. */
export const landlineView = (stored: string | null | undefined): string => {
  const { code, number } = fromStoredLandline(stored)
  return code === LANDLINE_DEFAULT_COUNTRY_CODE ? number : `${code} ${number}`
}
