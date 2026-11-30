import { buildMonthGrid, type CalendarEvent } from '@app/components/calendar'
import { ApiError } from '@app/config/httpClient'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { LiturgyCalendarItem, LiturgyImportResult, LiturgyReading, LiturgyReadingFormValues, LiturgyReadingInput, LiturgyView } from '../types/LiturgyReading.types'

/** The routes of the liturgy screens (rule F-22): the list, the add form (an optional date in `location.state`), the edit form (the id in `location.state`) and the import page. */
export const LITURGY_PATHS = Object.freeze({
  list: '/liturgy-calendar',
  add: '/add-liturgy-calendar',
  edit: '/edit-liturgy-calendar',
  import: '/import-reading',
} as const)

/** The choices of the "Choose View" switch; the values are the `LiturgyView` names. */
export const LITURGY_VIEW_OPTIONS = Object.freeze([{ value: 'calendar', label: 'Calendar' }, { value: 'grid', label: 'Grid' }] as const)

/** The view the switch holds (`'calendar'` or `'grid'`) as a `LiturgyView`; anything else is the calendar, the default. */
export const toLiturgyView = (value: string): LiturgyView => (value === 'grid' ? 'grid' : 'calendar')

/** The id a liturgy screen received in `location.state` (`navigate(path, { state: { id } })`), or `undefined` when there is none or it is not a positive whole number. */
export const liturgyIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  const { id } = state
  return typeof id === 'number' && Number.isSafeInteger(id) && id > 0 ? id : undefined
}

/** The date the add form was opened with from a free day of the calendar (`navigate(path, { state: { date } })`), as `yyyy-MM-dd`, or `''` when there is none. */
export const liturgyDateFromState = (state: unknown): string => {
  if (typeof state !== 'object' || state === null || !('date' in state)) return ''
  const { date } = state
  return typeof date === 'string' ? isoDatePart(date) : ''
}

/** The first and the last day of the weeks the month grid shows (`yyyy-MM-dd`, at most 42 days: inside the 62 days the API allows), the window `GetCalendar` is asked for. */
export const monthWindow = (month: Date): { from: string; to: string } => {
  const days = buildMonthGrid(month).flat()
  return { from: days[0]?.iso ?? '', to: days[days.length - 1]?.iso ?? '' }
}

/** A calendar entry of the API as the month grid's event. */
export const toCalendarEvent = (item: LiturgyCalendarItem): CalendarEvent => ({ id: item.liturgyId, date: item.liturgyDate, title: item.liturgyTitle })

/** The reading id of a clicked calendar event (`toCalendarEvent` stores it as the event id), or `undefined` when the id is not a positive whole number. */
export const liturgyIdOfEvent = (event: CalendarEvent): number | undefined => toPositiveInt(String(event.id))

/** A new form: the given date (a free day of the calendar, else today) and empty texts. */
export const emptyReading = (date: string): LiturgyReadingFormValues => ({
  liturgyDate: date, liturgyTitle: '', firstReading: '', psalms: '', secondReading: '', alleluia: '', gospel: '', dayOfSpecial: '', notes: '',
})

/** Fills the edit form from the API record; an optional text that was never set is empty. */
export const toFormValues = (reading: LiturgyReading): LiturgyReadingFormValues => ({
  liturgyDate: isoDatePart(reading.liturgyDate),
  liturgyTitle: reading.liturgyTitle,
  firstReading: reading.firstReading,
  psalms: reading.psalms ?? '',
  secondReading: reading.secondReading ?? '',
  alleluia: reading.alleluia,
  gospel: reading.gospel,
  dayOfSpecial: reading.dayOfSpecial ?? '',
  notes: reading.notes ?? '',
})

/** The body of an add or an update: the texts without the spaces around them, an empty optional text as `null` (the API stores it as null). */
export const toInput = (v: LiturgyReadingFormValues): LiturgyReadingInput => ({
  liturgyDate: v.liturgyDate,
  liturgyTitle: v.liturgyTitle.trim(),
  firstReading: v.firstReading.trim(),
  psalms: emptyToUndefined(v.psalms) ?? null,
  secondReading: emptyToUndefined(v.secondReading) ?? null,
  alleluia: v.alleluia.trim(),
  gospel: v.gospel.trim(),
  dayOfSpecial: emptyToUndefined(v.dayOfSpecial) ?? null,
  notes: emptyToUndefined(v.notes) ?? null,
})

/** The steps of the import page, in order (the legacy wording). */
export const LITURGY_IMPORT_STEPS = Object.freeze(['Download Template', 'Upload Data', 'Validate Data', 'Save Data'] as const)

/** The name the downloaded import template is saved under. */
export const LITURGY_IMPORT_TEMPLATE_FILE_NAME = 'LiturgyReadingTemplate.xlsx'

/** The validation result a refused import answer carries (a 422 holds the same shape as `ImportValidate` in its `resultData`), or `undefined` when the failure holds none. */
export const importResultFromError = (error: unknown): LiturgyImportResult | undefined => {
  if (!(error instanceof ApiError) || typeof error.body !== 'object' || error.body === null || !('resultData' in error.body)) return undefined
  const { resultData } = error.body
  if (typeof resultData !== 'object' || resultData === null || !('rows' in resultData) || !('errors' in resultData)) return undefined
  return Array.isArray(resultData.rows) && Array.isArray(resultData.errors) ? (resultData as LiturgyImportResult) : undefined
}
