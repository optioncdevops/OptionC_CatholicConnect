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

/** The text of any whole number for a select whose values may be negative codes (`-1` becomes `'-1'`, `7` becomes `'7'`); `''` when there is none (`null`, `undefined` or not a whole number). */
export const intToText = (value: number | null | undefined): string => (typeof value === 'number' && Number.isSafeInteger(value) ? String(value) : '')

/** The characters a file name cannot hold on Windows, macOS or Linux. */
const FILE_NAME_FORBIDDEN = /[\\/:*?"<>|]+/g

/** A text made safe as part of a file name: the forbidden characters removed, runs of spaces made one, trimmed (`'St. Mary: Parish'` becomes `'St. Mary Parish'`); `''` for `null`, `undefined` or blank. */
export const toFileNamePart = (text: string | null | undefined): string => (text ?? '').replace(FILE_NAME_FORBIDDEN, '').replace(/\s+/g, ' ').trim()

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

/** A number as the text of an input (`12.5` becomes `'12.5'`); `''` for `undefined`, `null` or a value that is not a finite number. */
export const numberToText = (value: number | null | undefined): string => (typeof value === 'number' && Number.isFinite(value) ? String(value) : '')

/** The filled parts joined with the separator (a blank, `null` or `undefined` part is left out), or `-` when nothing is filled: an address on one line. */
export const joinFilled = (parts: readonly (string | null | undefined)[], separator = ', '): string => {
  const filled = parts.map((part) => part?.trim() ?? '').filter((part) => part !== '')
  return filled.length > 0 ? filled.join(separator) : '-'
}

/**
 * The text cut to at most `maxLength` characters for a preview (a grid cell): white space collapsed, cut at the last space before the limit when there is
 * one, with `…` added when anything was cut; `''` for `null`, `undefined` or blank text.
 */
export const shortenText = (text: string | null | undefined, maxLength: number): string => {
  const flat = (text ?? '').replace(/\s+/g, ' ').trim()
  if (flat.length <= maxLength) return flat
  const cut = flat.slice(0, maxLength)
  const space = flat.charAt(maxLength) === ' ' ? maxLength : cut.lastIndexOf(' ')
  return `${(space > 0 ? cut.slice(0, space) : cut).trimEnd()}…`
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

/** A comma-joined list (`-1,G5,8601`) as its values, each trimmed, blank parts left out; `null`, `undefined` and blank input give `[]`. */
export const splitList = (text: string | null | undefined): string[] => (text ?? '').split(',').map((part) => part.trim()).filter((part) => part !== '')

/** A value of unknown type as display text: text unchanged, a finite number as written, a flag as `Yes` or `No`, anything else (`null`, `undefined`, an object) as `''`. */
export const valueToText = (value: unknown): string => {
  if (typeof value === 'string') return value
  if (typeof value === 'number' && Number.isFinite(value)) return String(value)
  if (typeof value === 'boolean') return value ? 'Yes' : 'No'
  return ''
}

/** A text escaped for an XML element or attribute (`&`, `<`, `>`, `"` and `'`); `null` and `undefined` give `''`. */
export const escapeXml = (text: string | null | undefined): string =>
  (text ?? '').replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;').replaceAll('"', '&quot;').replaceAll("'", '&apos;')

/** The text without the slashes at its end (`'https://host/'` becomes `'https://host'`); `''` for `null`, `undefined` or blank text. */
export const withoutTrailingSlash = (text: string | null | undefined): string => (text ?? '').trim().replace(/\/+$/, '')

/** The value of one name of a query string (`'?eventId=5'` and `'eventId'` give `'5'`); `null` when the name is not there. */
export const queryParam = (search: string, name: string): string | null => new URLSearchParams(search).get(name)

/** The first word of a full name (`'Mary Ann Smith'` becomes `'Mary'`); `''` for blank input. */
export const firstNameOf = (name: string | null | undefined): string => (name ?? '').trim().split(/\s+/)[0] ?? ''
