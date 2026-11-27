/** Matches a text made only of digits (a whole number without sign, decimals or spaces). */
const WHOLE_NUMBER = /^\d+$/

/** A text that is a whole number greater than zero (`'12'`) becomes that number; anything else (`null`, blank, `'0'`, `'-3'`, `'1.5'`, `'12a'`) becomes `undefined`. */
export const toPositiveInt = (text: string | null | undefined): number | undefined => {
  const trimmed = text?.trim() ?? ''
  if (!WHOLE_NUMBER.test(trimmed)) return undefined
  const value = Number(trimmed)
  return Number.isSafeInteger(value) && value > 0 ? value : undefined
}

/** The text of an id for a select or an input (`12` becomes `'12'`); `''` when there is none (`null`, `undefined`, zero, negative or not a number). */
export const idToText = (value: number | null | undefined): string => (typeof value === 'number' && Number.isSafeInteger(value) && value > 0 ? String(value) : '')

/** The text without the spaces around it, or `undefined` when nothing is left (`null`, `undefined`, `''`, `'   '`). */
export const emptyToUndefined = (text: string | null | undefined): string | undefined => {
  const trimmed = text?.trim() ?? ''
  return trimmed === '' ? undefined : trimmed
}

/** The number a text holds (`'3.5'` becomes `3.5`); `undefined` when the text is blank or not a number. */
export const toNumberOrUndefined = (text: string | null | undefined): number | undefined => {
  const trimmed = text?.trim() ?? ''
  if (trimmed === '') return undefined
  const value = Number(trimmed)
  return Number.isFinite(value) ? value : undefined
}

/** The filled parts joined with the separator (a blank, `null` or `undefined` part is left out), or `-` when nothing is filled: an address on one line. */
export const joinFilled = (parts: readonly (string | null | undefined)[], separator = ', '): string => {
  const filled = parts.map((part) => part?.trim() ?? '').filter((part) => part !== '')
  return filled.length > 0 ? filled.join(separator) : '-'
}

/** A label or a value turned into the PascalCase part of a control id (`'Mission Parish'` becomes `'MissionParish'`, `'a.pdf'` becomes `'APdf'`); `''` when nothing is left. */
export const toPascalCase = (text: string | null | undefined): string =>
  (text ?? '')
    .split(/[^A-Za-z0-9]+/)
    .filter(Boolean)
    .map((word) => word.charAt(0).toUpperCase() + word.slice(1))
    .join('')

/** A value that may be one item, a list or nothing, as a list: `null` and `undefined` give `[]`, one item gives `[item]`, a list stays itself (a legacy XML answer sends a one-item list as the item). */
export function toArray<T>(value: T | T[] | null | undefined): T[] {
  if (value === null || value === undefined) return []
  return Array.isArray(value) ? value : [value]
}

/** A flag sent as text as a boolean: `'1'` and `'true'` (any case, spaces ignored) give `true`; anything else (`'0'`, `'false'`, blank, `null`, `undefined`) gives `false`. */
export const flagToBoolean = (text: string | null | undefined): boolean => {
  const flag = text?.trim().toLowerCase() ?? ''
  return flag === '1' || flag === 'true'
}

/** The text trimmed and cut to at most `maxLength` characters (no marker added), for a value that must fit a column; `''` for `null`, `undefined` or blank text. */
export const limitText = (text: string | null | undefined, maxLength: number): string => (text ?? '').trim().slice(0, maxLength)

/** The text without the slashes at its end (`'https://host/'` becomes `'https://host'`); `''` for `null`, `undefined` or blank text. */
export const withoutTrailingSlash = (text: string | null | undefined): string => (text ?? '').trim().replace(/\/+$/, '')

/** The value of one name of a query string (`'?eventId=5'` and `'eventId'` give `'5'`); `null` when the name is not there. */
export const queryParam = (search: string, name: string): string | null => new URLSearchParams(search).get(name)
