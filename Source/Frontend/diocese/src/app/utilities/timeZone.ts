/**
 * Time zones of the apps. System timestamps (saved, created, updated) travel as UTC; a diocese has one authoritative time zone (one of the seven USA zones below, set in
 * General Settings) and its administrative records are shown in it, whatever the browser's own zone is. Zone rules (daylight saving included) come from the browser's
 * `Intl` data: no offset is written in the code. Only for timestamps: a date-only value (a birthday, a sacrament date) is not an instant and is never converted.
 */

/** One USA time zone a diocese can be set to. */
export interface UsaTimeZone {
  /** The IANA id the API stores (`America/Chicago`). */
  id: string
  /** The name people see. */
  label: string
}

/** The seven supported USA time zones, in the order of the dropdown (the same list as the API's `UsaTimeZones`). */
export const USA_TIME_ZONES: readonly UsaTimeZone[] = Object.freeze([
  { id: 'America/New_York', label: 'Eastern Time' },
  { id: 'America/Chicago', label: 'Central Time' },
  { id: 'America/Denver', label: 'Mountain Time' },
  { id: 'America/Phoenix', label: 'Mountain Time - Arizona' },
  { id: 'America/Los_Angeles', label: 'Pacific Time' },
  { id: 'America/Anchorage', label: 'Alaska Time' },
  { id: 'Pacific/Honolulu', label: 'Hawaii Time' },
])

/** The dropdown options of the supported zones (the shared dropdown shape: id is stored, value is the label shown). */
export const USA_TIME_ZONE_OPTIONS: readonly { id: string; value: string }[] = USA_TIME_ZONES.map((zone) => ({ id: zone.id, value: zone.label }))

/** The name of a supported zone (`Central Time`); the id itself for any other; `-` when empty. */
export const timeZoneLabel = (id: string | null | undefined): string => {
  const text = id?.trim() ?? ''
  return text === '' ? '-' : (USA_TIME_ZONES.find((zone) => zone.id === text)?.label ?? text)
}

/** Whether the browser knows the time zone id. */
export const isKnownTimeZone = (id: string | null | undefined): boolean => {
  const text = id?.trim() ?? ''
  if (text === '') return false
  try {
    new Intl.DateTimeFormat('en-US', { timeZone: text })
    return true
  } catch {
    return false
  }
}

/** The IANA id of the browser's own time zone, `UTC` when the browser cannot tell. */
export const browserTimeZoneId = (): string => {
  try {
    const id = new Intl.DateTimeFormat().resolvedOptions().timeZone
    return id === '' ? 'UTC' : id
  } catch {
    return 'UTC'
  }
}

/** Matches a date-time that already carries `Z` or an offset (`+05:30`). */
const HAS_OFFSET = /(Z|[+-]\d{2}:?\d{2})$/i

/** The instant of a UTC audit timestamp the API sends without `Z` (it is UTC); null when empty or not a date. */
export const parseUtcInstant = (value: string | null | undefined): Date | null => {
  const text = value?.trim() ?? ''
  if (text === '') return null
  const date = new Date(HAS_OFFSET.test(text) ? text : `${text}Z`)
  return Number.isNaN(date.getTime()) ? null : date
}

/** The parts of an instant in a zone, as the `Intl` formatter reports them. */
const partsInZone = (date: Date, timeZone: string): Record<string, string> => {
  const formatter = new Intl.DateTimeFormat('en-US', { timeZone, year: 'numeric', month: '2-digit', day: '2-digit', hour: 'numeric', minute: '2-digit', hour12: true })
  const parts: Record<string, string> = {}
  for (const part of formatter.formatToParts(date)) parts[part.type] = part.value
  return parts
}

/** The zone to use: the given one when the browser knows it, else the browser's own. */
const effectiveZone = (timeZoneId: string | null | undefined): string => (timeZoneId && isKnownTimeZone(timeZoneId) ? timeZoneId : browserTimeZoneId())

/**
 * The US date and 12-hour time `11/18/2026 2:05 PM` of a UTC timestamp, in the given time zone (the diocese's); the browser's zone when none is given; `-` when empty.
 * The same instant reads the same for every viewer of the diocese, in India or in Texas.
 */
export const formatUtcInstantInZone = (value: string | null | undefined, timeZoneId: string | null | undefined): string => {
  const date = parseUtcInstant(value)
  if (date === null) return '-'
  const parts = partsInZone(date, effectiveZone(timeZoneId))
  return `${parts.month ?? ''}/${parts.day ?? ''}/${parts.year ?? ''} ${parts.hour ?? ''}:${parts.minute ?? ''} ${(parts.dayPeriod ?? '').toUpperCase()}`
}

/** The calendar day `yyyy-MM-dd` of a UTC timestamp in the given zone (the day the grid shows); `''` when empty. */
export const isoDateInZone = (value: string | null | undefined, timeZoneId: string | null | undefined): string => {
  const date = parseUtcInstant(value)
  if (date === null) return ''
  const parts = partsInZone(date, effectiveZone(timeZoneId))
  return `${parts.year ?? ''}-${parts.month ?? ''}-${parts.day ?? ''}`
}

/** The 24-hour time `HH:mm` of a UTC timestamp in the given zone, for comparing with a stored local time; `''` when empty. */
export const isoTimeInZone = (value: string | null | undefined, timeZoneId: string | null | undefined): string => {
  const date = parseUtcInstant(value)
  if (date === null) return ''
  return new Intl.DateTimeFormat('en-GB', { timeZone: effectiveZone(timeZoneId), hour: '2-digit', minute: '2-digit', hourCycle: 'h23' }).format(date)
}
