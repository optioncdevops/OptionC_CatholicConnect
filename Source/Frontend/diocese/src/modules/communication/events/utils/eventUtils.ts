import { format, isValid, parseISO } from 'date-fns'
import { addMonths, buildMonthGrid, type CalendarEvent } from '@app/components/calendar'
import type { TableState } from '@app/components/dataTable'
import { ApiError } from '@app/config/httpClient'
import { formatDate, isoDatePart, localToUtcInstant, shiftIsoDate, todayIsoDate, toInputTime, utcInstantToLocal } from '@app/utilities/dateFormat'
import { formatUsPhone } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, intToText, joinFilled, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  EventCalendarReturnState, EventCalendarSource, EventCalendarQuery, EventConvertToNewsFormValues, EventConvertToNewsInput, EventDetail, EventFile, EventFilters, EventFormValues, EventInput, EventItem, EventLookup, EventOccurrence, EventQuery, EventUpdateInput,
} from '../types/Event.types'
import { EVENT_RECURRENCE, EVENT_RECURRENCE_OPTIONS, EVENT_STATUS, EVENT_STATUS_OPTIONS } from '../validators/Event.validator'

/** The Events list (menu feature Events) and the Diocese Calendar (menu feature 40): the route paths the access rights are read for. */
export const EVENTS_PATH = '/events'

/** The Data Acquisition page: its write right lets the person add a category through the + of a select. */
export const DATA_ACQUISITION_PATH = '/data-acquisition'
export const DIOCESE_CALENDAR_PATH = '/diocese-calendar'

/** The id the edit and view screens received in `location.state` (`{ id }`), or `undefined`. */
export const eventIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The filters of a new list: the upcoming events. */
export const INITIAL_EVENT_FILTERS: EventFilters = Object.freeze({ categoryId: '', status: '', when: '1' })

/** The query of the grid: the table state and the filters. */
export const toEventQuery = (filters: EventFilters, state: TableState): EventQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  categoryId: toPositiveInt(filters.categoryId),
  status: toPositiveInt(filters.status),
  when: toNumberOrUndefined(filters.when) ?? 0,
})

/** The options of a lookup select. */
export const lookupOptions = (items: EventLookup[]) => items.map((item) => ({ value: idToText(item.id), label: item.name }))

/** The word of a status (`Draft`, `Published`, `Archived`), or `-`. */
export const eventStatusName = (status: number): string => EVENT_STATUS_OPTIONS.find((option) => option.value === idToText(status))?.label ?? '-'

/** The badge tone of a status. */
export const eventStatusTone = (status: number): 'success' | 'neutral' | 'warning' => {
  const value = idToText(status)
  if (value === EVENT_STATUS.published) return 'success'
  if (value === EVENT_STATUS.archived) return 'warning'
  return 'neutral'
}

/** The word of a recurrence (`None`, `Weekly`, `Monthly`), or `-`. */
export const eventRecurrenceName = (recurrence: number): string => EVENT_RECURRENCE_OPTIONS.find((option) => option.value === intToText(recurrence))?.label ?? '-'

/** A `HH:mm` time as the 12-hour `h:mm a` the app shows everywhere (`18:00` is `6:00 PM`); the text itself when it is not a time. */
const twelveHourTime = (time: string): string => {
  const date = parseISO(`1970-01-01T${time}:00`)
  return isValid(date) ? format(date, 'h:mm a') : time
}

/** The time of an event: `All Day`, `6:00 PM - 8:00 PM`, `6:00 PM`, or `-` when no time is set. */
export const eventTimeText = (isAllDay: boolean, timeFrom: string | null, timeTo: string | null): string => {
  if (isAllDay) return 'All Day'
  const from = twelveHourTime(toInputTime(timeFrom))
  const to = twelveHourTime(toInputTime(timeTo))
  if (from !== '' && to !== '') return `${from} - ${to}`
  return from !== '' ? from : to !== '' ? `Until ${to}` : '-'
}

/** The days of an event: `11/28/2026`, or `11/28/2026 - 11/30/2026` when it lasts more than one day. */
export const eventDateText = (startDate: string, endDate: string): string =>
  isoDatePart(startDate) === isoDatePart(endDate) || isoDatePart(endDate) === '' ? formatDate(startDate) : `${formatDate(startDate)} - ${formatDate(endDate)}`

/** The repetition of an event (`Repeats Weekly Until 12/31/2026`), or `''` when it does not repeat. */
export const eventRecurrenceText = (recurrence: number, recurrenceUntil: string | null): string =>
  intToText(recurrence) === EVENT_RECURRENCE.none || intToText(recurrence) === '' ? '' : `Repeats ${eventRecurrenceName(recurrence)} Until ${formatDate(recurrenceUntil)}`

/** Where an event takes place: the venue and the address, `Online` when there is only a meeting link, or `-`. */
export const eventLocationText = (item: EventItem): string => {
  const place = joinFilled([item.venueName, item.address])
  return place === '-' && emptyToUndefined(item.onlineMeetingUrl) ? 'Online' : place
}

/** The registration of an event: `Not Required`, or `Required` with the deadline and the cost. */
export const eventRegistrationText = (item: EventItem): string =>
  item.isRegistrationRequired
    ? joinFilled(['Required', isoDatePart(item.registrationDeadline) === '' ? null : `Register By ${formatDate(item.registrationDeadline)}`, item.costInfo], ' | ')
    : 'Not Required'

/** The files of one kind, in their sort order. */
export const filesOfKind = (files: EventFile[], kind: number): EventFile[] => files.filter((file) => file.kind === kind).sort((a, b) => a.sortOrder - b.sortOrder || a.id - b.id)

/** Whether a stored file is an image (shown on the page) rather than a PDF (downloaded). */
export const isImageFile = (file: EventFile): boolean => file.contentType.toLowerCase().startsWith('image/')

/** A new form: a one-day, not repeating draft, not featured, for all parishes and every role. */
export const emptyEvent = (): EventFormValues => ({
  categoryId: '', title: '', startDate: '', endDate: '', isAllDay: false, timeFrom: '', timeTo: '', scheduleNote: '', venueName: '', address: '', mapUrl: '',
  onlineMeetingUrl: '', recurrence: EVENT_RECURRENCE.none, recurrenceUntil: '', shortDescription: '', description: '', isRegistrationRequired: false,
  registrationUrl: '', registrationDeadline: '', costInfo: '', contactName: '', contactEmail: '', contactPhone: '', status: EVENT_STATUS.draft, eventId: '', publishAt: '',
  expiresAt: '', isFeatured: false, allParishes: true, parishIds: [], roleIds: [],
})

/** Fills the edit form from the API answer. */
export const toEventFormValues = (detail: EventDetail): EventFormValues => {
  const { item } = detail
  return {
    categoryId: idToText(item.categoryId),
    title: item.title,
    startDate: isoDatePart(item.startDate),
    endDate: isoDatePart(item.endDate),
    isAllDay: item.isAllDay,
    timeFrom: toInputTime(item.timeFrom),
    timeTo: toInputTime(item.timeTo),
    scheduleNote: item.scheduleNote ?? '',
    venueName: item.venueName ?? '',
    address: item.address ?? '',
    mapUrl: item.mapUrl ?? '',
    onlineMeetingUrl: item.onlineMeetingUrl ?? '',
    recurrence: intToText(item.recurrence) || EVENT_RECURRENCE.none,
    recurrenceUntil: isoDatePart(item.recurrenceUntil),
    shortDescription: item.shortDescription,
    description: item.description,
    isRegistrationRequired: item.isRegistrationRequired,
    registrationUrl: item.registrationUrl ?? '',
    registrationDeadline: isoDatePart(item.registrationDeadline),
    costInfo: item.costInfo ?? '',
    contactName: item.contactName ?? '',
    contactEmail: item.contactEmail ?? '',
    contactPhone: formatUsPhone(item.contactPhone),
    status: idToText(item.status),
    eventId: idToText(item.id),
    publishAt: utcInstantToLocal(item.publishAt),
    expiresAt: utcInstantToLocal(item.expiresAt),
    isFeatured: item.isFeatured,
    allParishes: item.allParishes,
    parishIds: detail.parishes.map((parish) => idToText(parish.id)),
    roleIds: detail.roles.map((role) => idToText(role.id)),
  }
}

/** An optional text as the API reads it: trimmed, or null when blank. */
const textOrNull = (value: string): string | null => emptyToUndefined(value) ?? null

/** The ids of a multi-select as numbers. */
const toIds = (values: string[]): number[] => values.map((value) => toPositiveInt(value)).filter((id): id is number => id !== undefined)

/**
 * The JSON body of an add. The times are null for an all-day event, Repeat Until for an event that does not repeat, and the registration link, deadline and cost
 * when no registration is required (the form hides them). The parishes are sent only when All Parishes is off.
 */
export const toEventInput = (v: EventFormValues): EventInput => {
  const repeats = v.recurrence !== EVENT_RECURRENCE.none
  return {
    categoryId: toPositiveInt(v.categoryId) ?? 0,
    title: v.title.trim(),
    startDate: v.startDate,
    endDate: v.endDate,
    isAllDay: v.isAllDay,
    timeFrom: v.isAllDay ? null : textOrNull(toInputTime(v.timeFrom)),
    timeTo: v.isAllDay ? null : textOrNull(toInputTime(v.timeTo)),
    scheduleNote: textOrNull(v.scheduleNote),
    venueName: textOrNull(v.venueName),
    address: textOrNull(v.address),
    mapUrl: textOrNull(v.mapUrl),
    onlineMeetingUrl: textOrNull(v.onlineMeetingUrl),
    recurrence: toNumberOrUndefined(v.recurrence) ?? 0,
    recurrenceUntil: repeats ? textOrNull(v.recurrenceUntil) : null,
    shortDescription: v.shortDescription.trim(),
    description: v.description,
    isRegistrationRequired: v.isRegistrationRequired,
    registrationUrl: v.isRegistrationRequired ? textOrNull(v.registrationUrl) : null,
    registrationDeadline: v.isRegistrationRequired ? textOrNull(v.registrationDeadline) : null,
    costInfo: v.isRegistrationRequired ? textOrNull(v.costInfo) : null,
    contactName: textOrNull(v.contactName),
    contactEmail: textOrNull(v.contactEmail),
    contactPhone: textOrNull(v.contactPhone),
    status: toPositiveInt(v.status) ?? 0,
    // The API needs a publish moment, so a draft saved without a Publish Date takes the moment it was saved.
    publishAt: localToUtcInstant(v.publishAt) ?? new Date().toISOString().replace(/\.\d{3}Z$/, 'Z'),
    expiresAt: localToUtcInstant(v.expiresAt) ?? null,
    isFeatured: v.isFeatured,
    allParishes: v.allParishes,
    parishIds: v.allParishes ? [] : toIds(v.parishIds),
    roleIds: toIds(v.roleIds),
  }
}

/** The JSON body of an update. */
export const toEventUpdateInput = (id: number, v: EventFormValues): EventUpdateInput => ({ ...toEventInput(v), id })

//#region Month view

/** The first day of the current month. */
export const currentEventMonth = (): Date => addMonths(parseISO(todayIsoDate()), 0)

/** The calendar query of a month: the first and the last day the grid shows (at most 42 days; the API reads at most 62) and the category filter. */
export const toEventCalendarQuery = (month: Date, categoryId: string): EventCalendarQuery => {
  const days = buildMonthGrid(month).flat()
  return { fromDate: days[0]?.iso ?? '', toDate: days[days.length - 1]?.iso ?? '', categoryId: toPositiveInt(categoryId) }
}

/** Events shown in a day of the Month view before its "+N More" button. */
export const EVENT_CALENDAR_MAX_PER_DAY = 3

/** The sources of the Month view with their legend label and tone: a diocese event in the warning tone, a parish event in the primary tone. */
export const EVENT_CALENDAR_SOURCES: readonly { key: EventCalendarSource; label: string; tone: 'warning' | 'primary' }[] = [
  { key: 'diocese', label: 'Diocese Events', tone: 'warning' },
  { key: 'parish', label: 'Parish Events', tone: 'primary' },
]

/** Every source on: what the Month view shows at first (All). */
export const ALL_EVENT_CALENDAR_SOURCES: readonly EventCalendarSource[] = EVENT_CALENDAR_SOURCES.map((source) => source.key)

/** The sources a filter chip list holds, keeping only the known keys. */
export const toEventCalendarSources = (keys: readonly string[]): EventCalendarSource[] => EVENT_CALENDAR_SOURCES.filter((source) => keys.includes(source.key)).map((source) => source.key)

/** One day of an occurrence on the calendar, with the event it opens, its source, its time and its category (shown in the day dialog). */
export interface EventCalendarEntry extends CalendarEvent {
  eventId: number
  source: EventCalendarSource
  timeText: string
  categoryName: string
}

/** The entries of the chosen sources. */
export const filterEventCalendarEntries = (entries: readonly EventCalendarEntry[], sources: readonly EventCalendarSource[]): EventCalendarEntry[] =>
  entries.filter((entry) => sources.includes(entry.source))

/** True when no entry falls inside the shown month (the grid also shows days of the months around it). */
export const isEventMonthEmpty = (entries: readonly EventCalendarEntry[], month: Date): boolean => {
  const prefix = format(month, 'yyyy-MM')
  return !entries.some((entry) => entry.date.startsWith(prefix))
}

/** The screens the event view may return to (anything else in `location.state` is ignored). */
const EVENT_VIEW_ORIGINS: readonly string[] = [EVENTS_PATH, DIOCESE_CALENDAR_PATH]

/** The `location.state` of `/view-event` opened from the Month view: the event, the screen to return to and what the view showed. */
export const toEventViewState = (eventId: number, origin: string, calendar: EventCalendarReturnState) => ({ id: eventId, origin, calendar })

/** The screen `/view-event` was opened from (Events or Diocese Calendar), or `undefined` when the state names none. */
export const eventOriginFromState = (state: unknown): string | undefined => {
  if (typeof state !== 'object' || state === null || !('origin' in state) || typeof state.origin !== 'string') return undefined
  return EVENT_VIEW_ORIGINS.includes(state.origin) ? state.origin : undefined
}

/** The month, category and sources the Month view showed (handed back by `/view-event`), or `undefined`. */
export const calendarFromState = (state: unknown): EventCalendarReturnState | undefined => {
  if (typeof state !== 'object' || state === null || !('calendar' in state) || typeof state.calendar !== 'object' || state.calendar === null) return undefined
  const calendar: { month?: unknown; categoryId?: unknown; sources?: unknown } = state.calendar
  if (typeof calendar.month !== 'string' || !isValid(parseISO(calendar.month))) return undefined
  const sources: unknown[] = Array.isArray(calendar.sources) ? calendar.sources : []
  return {
    month: calendar.month,
    categoryId: typeof calendar.categoryId === 'string' ? calendar.categoryId : '',
    sources: Array.isArray(calendar.sources) ? toEventCalendarSources(sources.filter((key): key is string => typeof key === 'string')) : [...ALL_EVENT_CALENDAR_SOURCES],
  }
}

/** The Month view's state as handed to `/view-event`. */
export const toEventCalendarReturnState = (month: Date, categoryId: string, sources: readonly EventCalendarSource[]): EventCalendarReturnState => ({
  month: format(month, 'yyyy-MM-dd'),
  categoryId,
  sources: [...sources],
})

/** The month a returned state shows (its first day), or the current month. */
export const eventMonthFromReturnState = (calendar: EventCalendarReturnState | undefined): Date => (calendar ? addMonths(parseISO(calendar.month), 0) : currentEventMonth())

/** The title of an occurrence on the calendar: the start time first unless it is all-day. */
const occurrenceTitle = (occurrence: EventOccurrence): string => {
  const time = occurrence.isAllDay ? '' : toInputTime(occurrence.timeFrom)
  return time === '' ? occurrence.title : `${time} ${occurrence.title}`
}

/**
 * The calendar entries of the occurrences inside the shown range: one per day, a multi-day occurrence joined into one bar (`span`), a diocese event in the
 * warning tone. The entry id is unique on the page (event, occurrence start and day).
 */
export const toEventCalendarEntries = (occurrences: EventOccurrence[], range: EventCalendarQuery): EventCalendarEntry[] => {
  const entries: EventCalendarEntry[] = []
  for (const occurrence of occurrences) {
    const start = isoDatePart(occurrence.occurrenceStart)
    const end = isoDatePart(occurrence.occurrenceEnd) || start
    if (start === '') continue
    const multiDay = end > start
    let day = start < range.fromDate ? range.fromDate : start
    const last = end > range.toDate ? range.toDate : end
    while (day !== '' && day <= last) {
      entries.push({
        id: `${String(occurrence.eventId)}-${start}-${day}`,
        eventId: occurrence.eventId,
        date: day,
        title: occurrenceTitle(occurrence),
        tone: occurrence.isDiocese ? 'warning' : 'primary',
        source: occurrence.isDiocese ? 'diocese' : 'parish',
        timeText: eventTimeText(occurrence.isAllDay, occurrence.timeFrom, occurrence.timeTo),
        categoryName: occurrence.categoryName,
        span: multiDay ? (day === start ? 'start' : day === end ? 'end' : 'middle') : undefined,
      })
      day = shiftIsoDate(day, 0, 1)
    }
  }
  return entries
}

//#endregion

/** The News list: the route path the News right is read for (Convert To News needs Read/Write on News and on Events). */
export const NEWS_PATH = '/news'

/** The HTTP status of a refused conversion of an event that was already converted. */
const ALREADY_CONVERTED_STATUS = 409

/** True for a published event (Convert To News is offered for published events only). */
export const isPublishedEvent = (status: number): boolean => idToText(status) === EVENT_STATUS.published

/**
 * True when a published event is over: its last day (the end date, or the end of its repeats) is before today. A preview for the Convert To News button; the API
 * decides with the UTC date and is authoritative.
 */
export const canConvertEventToNews = (event: { status: number; endDate: string; recurrence: number; recurrenceUntil: string | null }): boolean => {
  const endDate = isoDatePart(event.endDate)
  const until = idToText(event.recurrence) === EVENT_RECURRENCE.none ? '' : isoDatePart(event.recurrenceUntil)
  const lastDate = until > endDate ? until : endDate
  return isPublishedEvent(event.status) && lastDate !== '' && lastDate < todayIsoDate()
}

/** The body of `ConvertEventToNews`. */
export const toConvertToNewsInput = (eventId: number, values: EventConvertToNewsFormValues): EventConvertToNewsInput => ({ eventId, categoryId: toPositiveInt(values.categoryId) ?? 0 })

/** The news item a refused conversion points at: a 409 (already converted) carries the id of the news item made from the event earlier; otherwise `undefined`. */
export const convertedNewsIdFromError = (error: unknown): number | undefined => {
  if (!(error instanceof ApiError) || error.status !== ALREADY_CONVERTED_STATUS || typeof error.body !== 'object' || error.body === null || !('resultData' in error.body)) return undefined
  return typeof error.body.resultData === 'number' ? error.body.resultData : undefined
}
