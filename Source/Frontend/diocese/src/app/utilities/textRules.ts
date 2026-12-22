/*
 * Yes-or-no checks of a typed value that several form validators share: a possible US phone number, a city name, a full website address and text that carries no
 * HTML tag. A check never decides whether a value is required: an empty value passes, so the required rule of the field answers it. The backend keeps the same
 * checks in `CatholicConnect.Unified/InputRules.cs` and stays authoritative; change both together.
 */

/** The characters a typed phone number may hold: digits, a plus sign, brackets, dashes, dots and white space. */
const PHONE_CHARACTERS = /^[0-9+()\-.\s]+$/

/** Ten national digits of the North American numbering plan: the area code and the exchange start with 2 to 9 and neither is a service code (N11). */
const NORTH_AMERICAN_DIGITS = /^[2-9](?!11)\d{2}[2-9](?!11)\d{6}$/

/** A city name: it starts with a letter and holds only letters, marks, spaces, periods, apostrophes and hyphens. */
const CITY_SHAPE = /^\p{L}[\p{L}\p{M} .'’-]*$/u

/** A name: it starts with a letter and holds only letters, marks, spaces, periods, apostrophes and hyphens. */
const NAME_SHAPE = /^\p{L}[\p{L}\p{M} .'’-]*$/u

/** A zip code that cannot exist although its shape is right: five zeros, or a ZIP+4 whose add-on is four zeros. */
const IMPOSSIBLE_ZIP = /^(?:0{5}(?:-\d{4})?|\d{5}-0{4})$/

/** An id or code a person types: it starts with a letter or a digit and holds only letters, digits, periods, underscores and hyphens (no space). */
const CODE_SHAPE = /^[A-Za-z0-9][A-Za-z0-9._-]*$/

/** A full website address: http or https, a host of dot-separated labels ending in a letter-only top-level domain, an optional port and path. */
const WEBSITE_SHAPE = /^https?:\/\/([a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z]{2,63}(?::\d{1,5})?(?:[/?#]\S*)?$/i

/** An opening or closing HTML tag, a comment or a declaration: a less-than sign followed by a letter, a slash, an exclamation mark or a question mark. */
const HTML_TAG = /<\s*(?:[/!?]|[a-z])/i

/** The national digits of a typed number: the country code 1 is dropped when the number was typed with a plus sign or as eleven digits. */
const nationalDigits = (value: string): string => {
  const digits = value.replace(/\D/g, '')
  const typedWithCode = value.trimStart().startsWith('+') || digits.length === 11
  return typedWithCode && digits.startsWith('1') ? digits.slice(1) : digits
}

/**
 * Whether a typed text is a phone number that can exist in the North American numbering plan: ten digits (a leading country code 1 is allowed), an area code and
 * an exchange that start with 2 to 9 and are not service codes. "(000) 000-0000" and "(123) 456-7890" are refused; "(415) 555-2671" passes. An empty value passes.
 */
export const isUsPhoneNumber = (value: string | null | undefined): boolean => {
  if (value === null || value === undefined || value.trim() === '') return true
  return PHONE_CHARACTERS.test(value) && NORTH_AMERICAN_DIGITS.test(nationalDigits(value))
}

/** Whether a text is a city name ("St. Louis", "O'Fallon", "Winston-Salem"); "12345 @#$" is refused. An empty value passes. */
export const isCityName = (value: string | null | undefined): boolean => {
  if (value === null || value === undefined || value.trim() === '') return true
  return CITY_SHAPE.test(value.trim())
}

/** Whether a text is a name ("Archdiocese of Cincinnati", "St. Mary's", "Fort Wayne-South Bend"); digits, symbols such as `#` `&` `(` and HTML tags are refused. An empty value passes. */
export const isNameText = (value: string | null | undefined): boolean => {
  if (value === null || value === undefined || value.trim() === '') return true
  return NAME_SHAPE.test(value.trim())
}

/** Whether a zip code is possible: not five zeros and not a ZIP+4 with the add-on 0000 ("00000-0000" and "45202-0000" are refused, "45202" and "45202-1234" pass). It does not check the shape or the state. An empty value passes. */
export const isPossibleZipCode = (value: string | null | undefined): boolean => {
  if (value === null || value === undefined || value.trim() === '') return true
  return !IMPOSSIBLE_ZIP.test(value.trim())
}

/** Whether a text is an id or code ("CL-001", "DN_12", "test-1"); "<br>", "DN 12", "DN@1" and "DN#1" are refused. An empty value passes. */
export const isCodeText = (value: string | null | undefined): boolean => {
  if (value === null || value === undefined || value.trim() === '') return true
  return CODE_SHAPE.test(value.trim())
}

/** Whether a text is a full website address ("https://www.example.org/about"); "http://x" and "https://localhost" are refused. An empty value passes. */
export const isWebsiteAddress = (value: string | null | undefined): boolean => {
  if (value === null || value === undefined || value.trim() === '') return true
  return WEBSITE_SHAPE.test(value.trim())
}

/** Whether a plain text carries an HTML tag, comment or declaration ("<b>Name</b>"); "5 < 6" is plain text. Never use it on a rich-text field. */
export const containsHtmlTag = (value: string | null | undefined): boolean => value !== null && value !== undefined && HTML_TAG.test(value)
