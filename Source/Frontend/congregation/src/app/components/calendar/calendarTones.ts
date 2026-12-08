/**
 * The colour tones of calendar entries: the five theme tones and ten more, so a calendar with many kinds of entries can give each kind its own colour. A page
 * passes a tone name (often one stored with the data); `toCalendarTone` turns any other text into `neutral`.
 */
export const CALENDAR_TONES = [
  'primary', 'success', 'warning', 'danger', 'neutral', 'info', 'indigo', 'teal', 'cyan', 'orange', 'lime', 'fuchsia', 'rose', 'yellow', 'pink',
] as const

export type CalendarTone = (typeof CALENDAR_TONES)[number]

/** The chip classes of each tone (light and dark). */
export const CALENDAR_TONE_CLASS: Record<CalendarTone, string> = {
  neutral: 'bg-surface-muted text-fg-muted ring-line',
  primary: 'bg-primary-50 text-primary-700 ring-primary-200 dark:bg-primary-950 dark:text-primary-200 dark:ring-primary-800',
  success: 'bg-success-50 text-success-700 ring-success-500/30 dark:bg-success-700/20 dark:text-success-400',
  warning: 'bg-warning-50 text-warning-700 ring-warning-500/30 dark:bg-warning-700/20 dark:text-warning-400',
  danger: 'bg-danger-50 text-danger-700 ring-danger-500/30 dark:bg-danger-700/20 dark:text-danger-400',
  info: 'bg-info-50 text-info-700 ring-info-500/30 dark:bg-info-700/20 dark:text-info-400',
  indigo: 'bg-indigo-50 text-indigo-700 ring-indigo-500/30 dark:bg-indigo-700/20 dark:text-indigo-300',
  teal: 'bg-teal-50 text-teal-700 ring-teal-500/30 dark:bg-teal-700/20 dark:text-teal-300',
  cyan: 'bg-cyan-50 text-cyan-800 ring-cyan-500/30 dark:bg-cyan-700/20 dark:text-cyan-300',
  orange: 'bg-orange-50 text-orange-700 ring-orange-500/30 dark:bg-orange-700/20 dark:text-orange-300',
  lime: 'bg-lime-50 text-lime-800 ring-lime-500/30 dark:bg-lime-700/20 dark:text-lime-300',
  fuchsia: 'bg-fuchsia-50 text-fuchsia-700 ring-fuchsia-500/30 dark:bg-fuchsia-700/20 dark:text-fuchsia-300',
  rose: 'bg-rose-50 text-rose-700 ring-rose-500/30 dark:bg-rose-700/20 dark:text-rose-300',
  yellow: 'bg-yellow-50 text-yellow-800 ring-yellow-500/30 dark:bg-yellow-700/20 dark:text-yellow-300',
  pink: 'bg-pink-50 text-pink-700 ring-pink-500/30 dark:bg-pink-700/20 dark:text-pink-300',
}

/** The dot (swatch) class of each tone: a solid colour for legends and filter chips. */
export const CALENDAR_TONE_DOT: Record<CalendarTone, string> = {
  neutral: 'bg-fg-subtle',
  primary: 'bg-primary-500',
  success: 'bg-success-500',
  warning: 'bg-warning-500',
  danger: 'bg-danger-500',
  info: 'bg-info-500',
  indigo: 'bg-indigo-500',
  teal: 'bg-teal-500',
  cyan: 'bg-cyan-500',
  orange: 'bg-orange-500',
  lime: 'bg-lime-500',
  fuchsia: 'bg-fuchsia-500',
  rose: 'bg-rose-500',
  yellow: 'bg-yellow-500',
  pink: 'bg-pink-500',
}

const TONES: readonly string[] = CALENDAR_TONES

/** A tone name as a `CalendarTone`; an unknown or empty name is `neutral`. */
export const toCalendarTone = (name: string | null | undefined): CalendarTone => (TONES.includes(name ?? '') ? (name as CalendarTone) : 'neutral')
