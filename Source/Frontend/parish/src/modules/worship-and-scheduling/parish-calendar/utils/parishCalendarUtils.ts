import { buildMonthGrid, formatIsoDate, toCalendarTone, type AgendaItem, type CalendarEvent, type CalendarTone } from '@app/components/calendar'
import { formatClockTime, formatDate, isoDatePart, isoTimePart, joinDateTime, monthEndIsoDate, monthStartIsoDate, shiftIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, intToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  CalendarCategory, CalendarDetailLine, CalendarItem, CalendarItemFormValues, CalendarItemInput, CalendarItemUpdateInput, LiturgyReading, ParishCalendarEntry,
  ParishCalendarSource,
} from '../types/ParishCalendar.types'

/** The source of the calendar's own items (the only entries this page edits). */
export const CALENDAR_ITEM_SOURCE: ParishCalendarSource = 1

/** The source of the liturgy readings (their texts open in the details). */
export const LITURGY_READING_SOURCE: ParishCalendarSource = 7

/** The name of each source and where it is changed (a calendar item is changed here, so it has no note). */
export const CALENDAR_SOURCES: Record<ParishCalendarSource, { label: string; note: string }> = {
  1: { label: 'Calendar Item', note: '' },
  2: { label: 'Activity', note: 'This activity is changed on the Activities page.' },
  3: { label: 'Meeting', note: 'This meeting is changed on the Meetings page of its group.' },
  4: { label: 'Worship Service', note: 'This worship service is changed in the Worship Planner.' },
  5: { label: 'Rehearsal', note: 'This rehearsal is changed in the Worship Planner.' },
  6: { label: 'Mass', note: 'This mass is changed on the Mass Schedule page.' },
  7: { label: 'Liturgy Reading', note: 'The readings are published by the Acutis portal.' },
}

/** The statuses of a calendar item (the activity statuses of the API). */
export const CALENDAR_STATUS_OPTIONS = [
  { value: '1', label: 'Planned' },
  { value: '2', label: 'Pending' },
  { value: '3', label: 'In Progress' },
  { value: '4', label: 'Completed' },
  { value: '5', label: 'Postponed' },
  { value: '6', label: 'Canceled' },
] as const

/** How an item repeats (`CalendarRecurrence`). */
export const CALENDAR_RECURRENCE_OPTIONS = [
  { value: '0', label: 'Does Not Repeat' },
  { value: '1', label: 'Daily' },
  { value: '2', label: 'Weekly' },
  { value: '3', label: 'Monthly' },
  { value: '4', label: 'Yearly' },
] as const

/** The reminders, in minutes before the start. */
export const CALENDAR_REMINDER_OPTIONS = [
  { value: '15', label: '15 Minutes Before' },
  { value: '60', label: '1 Hour Before' },
  { value: '1440', label: '1 Day Before' },
  { value: '10080', label: '1 Week Before' },
] as const

/** The first and the last day (`yyyy-MM-dd`) the grid of a month shows: the range the calendar reads (at most 42 days; the API reads at most 62). */
export const calendarGridRange = (month: Date): { fromDate: string; toDate: string } => {
  const days = buildMonthGrid(month).flat()
  return { fromDate: days[0]?.iso ?? '', toDate: days[days.length - 1]?.iso ?? '' }
}

/** The first and the last day (`yyyy-MM-dd`) of the month itself: the range the list view shows. */
export const calendarMonthRange = (month: Date): { fromDate: string; toDate: string } => {
  const day = formatIsoDate(month)
  return { fromDate: monthStartIsoDate(day), toDate: monthEndIsoDate(day) }
}

/** The tone of each category id, from the colour stored with the category. */
export const categoryTones = (categories: CalendarCategory[]): Map<number, CalendarTone> => new Map(categories.map((category) => [category.id, toCalendarTone(category.tone)]))

/** The name of each category id. */
export const categoryNames = (categories: CalendarCategory[]): Map<number, string> => new Map(categories.map((category) => [category.id, category.name]))

/** The days (`yyyy-MM-dd`) an entry covers inside a range, first to last. */
export const entryDays = (entry: ParishCalendarEntry, fromDate: string, toDate: string): string[] => {
  const start = isoDatePart(entry.startDate)
  const end = isoDatePart(entry.endDate) || start
  const days: string[] = []
  for (let day = start > fromDate ? start : fromDate; day !== '' && day <= end && day <= toDate; day = shiftIsoDate(day, 0, 1)) days.push(day)
  return days
}

/** The entries with at least one day inside a range (the month itself, for the counts of the chips). */
export const entriesInRange = (entries: ParishCalendarEntry[], fromDate: string, toDate: string): ParishCalendarEntry[] =>
  entries.filter((entry) => entryDays(entry, fromDate, toDate).length > 0)

/** The key of one day of an entry: the source, the row and the day (a recurring item and a mass come once per day with the same row). */
export const entryKey = (entry: ParishCalendarEntry, day: string): string => `${String(entry.sourceKind)}-${String(entry.sourceId)}-${day}`

/** The time text of an entry ("6:00 PM - 8:00 PM", "6:00 PM", "All Day"). */
export const entryTimeText = (entry: ParishCalendarEntry): string => {
  const start = formatClockTime(entry.startTime)
  const end = formatClockTime(entry.endTime)
  if (start === '') return 'All Day'
  return end === '' || end === start ? start : `${start} - ${end}`
}

/** The entries in the order of a day: all-day entries first, then by start time, then by title. */
export const sortEntries = (entries: ParishCalendarEntry[]): ParishCalendarEntry[] =>
  [...entries].sort((a, b) => (a.startTime ?? '').localeCompare(b.startTime ?? '') || a.title.localeCompare(b.title))

/** The entries whose category is shown (a category not in `hidden`). */
export const visibleEntries = (entries: ParishCalendarEntry[], hidden: ReadonlySet<number>): ParishCalendarEntry[] => entries.filter((entry) => !hidden.has(entry.categoryId))

/** One option of the Category filter per category, with the number of its entries in the range shown ("Mass (4)"). */
export const toCategoryOptions = (categories: CalendarCategory[], entries: ParishCalendarEntry[]): { id: string; value: string }[] => {
  const counts = new Map<number, number>()
  for (const entry of entries) counts.set(entry.categoryId, (counts.get(entry.categoryId) ?? 0) + 1)
  return categories.map((category) => ({ id: idToText(category.id), value: `${category.name} (${intToText(counts.get(category.id) ?? 0)})` }))
}

/** The categories turned off, from the ids picked in the Category filter (nothing picked shows every category). */
export const hiddenCategories = (categories: CalendarCategory[], onKeys: string[]): Set<number> =>
  new Set(onKeys.length === 0 ? [] : categories.filter((category) => !onKeys.includes(idToText(category.id))).map((category) => category.id))

/**
 * One month event per day of each entry inside the grid: a timed entry shows its start time before the title, the days of an entry over several days join
 * into one bar.
 */
export const toCalendarEvents = (entries: ParishCalendarEntry[], tones: Map<number, CalendarTone>, fromDate: string, toDate: string): CalendarEvent[] =>
  sortEntries(entries).flatMap((entry) => {
    const start = isoDatePart(entry.startDate)
    const end = isoDatePart(entry.endDate) || start
    const time = formatClockTime(entry.startTime)
    const title = time === '' ? entry.title : `${time} ${entry.title}`
    return entryDays(entry, fromDate, toDate).map((day): CalendarEvent => ({
      id: entryKey(entry, day),
      date: day,
      title,
      tone: tones.get(entry.categoryId) ?? 'neutral',
      span: start === end ? undefined : day === start ? 'start' : day === end ? 'end' : 'middle',
    }))
  })

/** One list item per day of each entry inside the range: the time, the title, the place and group, and the category. */
export const toAgendaItems = (entries: ParishCalendarEntry[], tones: Map<number, CalendarTone>, names: Map<number, string>, fromDate: string, toDate: string): AgendaItem[] =>
  sortEntries(entries).flatMap((entry) => {
    const subtitle = joinFilled([entry.location, entry.groupName, entry.coordinator], ' · ')
    return entryDays(entry, fromDate, toDate).map((day): AgendaItem => ({
      id: entryKey(entry, day),
      date: day,
      time: entryTimeText(entry),
      title: entry.title,
      subtitle: subtitle === '-' ? undefined : subtitle,
      label: names.get(entry.categoryId),
      tone: tones.get(entry.categoryId) ?? 'neutral',
    }))
  })

/** The entry of each event and list key, so a click finds its entry and day. */
export const entriesByKey = (entries: ParishCalendarEntry[], fromDate: string, toDate: string): Map<string, { entry: ParishCalendarEntry; day: string }> =>
  new Map(entries.flatMap((entry) => entryDays(entry, fromDate, toDate).map((day) => [entryKey(entry, day), { entry, day }] as const)))

/** The text of a status, `''` when there is none. */
export const calendarStatusText = (status: number | null): string => CALENDAR_STATUS_OPTIONS.find((option) => option.value === idToText(status))?.label ?? ''

/** The date text of an entry: its day, or its first and last day. */
export const entryDateText = (entry: ParishCalendarEntry, day: string): string => {
  const start = isoDatePart(entry.startDate)
  const end = isoDatePart(entry.endDate) || start
  return start === end ? formatDate(day) : `${formatDate(start)} - ${formatDate(end)}`
}

/** The filled lines of the details dialog of an entry, in the order of the form. */
export const entryDetailLines = (entry: ParishCalendarEntry, day: string, category: string | undefined): CalendarDetailLine[] =>
  [
    { id: 'txtEntryCategory', label: 'Category', value: category ?? '' },
    { id: 'txtEntryDate', label: 'Date', value: entryDateText(entry, day) },
    { id: 'txtEntryTime', label: 'Time', value: entryTimeText(entry) },
    { id: 'txtEntryLocation', label: 'Location / Venue', value: entry.location ?? '' },
    { id: 'txtEntryCoordinator', label: 'Celebrant / Coordinator', value: entry.coordinator ?? '' },
    { id: 'txtEntryGroup', label: 'Group', value: entry.groupName ?? '' },
    { id: 'txtEntryStatus', label: 'Status', value: calendarStatusText(entry.status) },
    { id: 'txtEntrySource', label: 'Source', value: CALENDAR_SOURCES[entry.sourceKind].label },
    { id: 'txtEntryNotes', label: 'Notes', value: entry.notes ?? '' },
  ].filter((line) => line.value.trim() !== '')

/** The filled lines of a reading, in the legacy order. */
export const readingLines = (reading: LiturgyReading): CalendarDetailLine[] =>
  [
    { id: `txtReading${String(reading.id)}DayOfSpecial`, label: 'Day Of Special', value: reading.dayOfSpecial ?? '' },
    { id: `txtReading${String(reading.id)}FirstReading`, label: 'First Reading', value: reading.firstReading ?? '' },
    { id: `txtReading${String(reading.id)}Psalms`, label: 'Psalms', value: reading.psalms ?? '' },
    { id: `txtReading${String(reading.id)}SecondReading`, label: 'Second Reading', value: reading.secondReading ?? '' },
    { id: `txtReading${String(reading.id)}Alleluia`, label: 'Alleluia', value: reading.alleluia ?? '' },
    { id: `txtReading${String(reading.id)}Gospel`, label: 'Gospel', value: reading.gospel ?? '' },
    { id: `txtReading${String(reading.id)}Notes`, label: 'Notes', value: reading.notes ?? '' },
  ].filter((line) => line.value.trim() !== '')

/**
 * The categories Add Item offers: the active ones the Activities page does not fill; the category of the item being edited is kept when it is no longer
 * offered, so the form still shows it (the server refuses to save it there).
 */
export const itemCategoryOptions = (categories: CalendarCategory[], item: CalendarItem | undefined): { value: string; label: string }[] => {
  const choices = categories.filter((category) => !category.isFromActivities).map((category) => ({ value: idToText(category.id), label: category.name }))
  return item && !choices.some((choice) => choice.value === idToText(item.categoryId)) ? [...choices, { value: idToText(item.categoryId), label: item.categoryName }] : choices
}

/** The id the edit screen received in `location.state` (`{ id }`), or `undefined`. */
export const calendarItemIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The day the add screen received in `location.state` (`{ date }`), or today. */
export const calendarItemDateFromState = (state: unknown): string => {
  if (typeof state !== 'object' || state === null || !('date' in state) || typeof state.date !== 'string') return todayIsoDate()
  return isoDatePart(state.date) || todayIsoDate()
}

/** A new form on a day: planned, once, no times yet. */
export const emptyCalendarItem = (day: string): CalendarItemFormValues => ({
  categoryId: '', title: '', description: '', location: '', coordinator: '', targetAudience: '', isAllDay: false, startDate: day, startTime: '', endDate: day, endTime: '',
  recurrence: '0', recursUntil: '', reminderMinutes: '', status: '1',
})

/** Fills the edit form from the API row. */
export const toCalendarItemFormValues = (item: CalendarItem): CalendarItemFormValues => ({
  categoryId: idToText(item.categoryId),
  title: item.title,
  description: item.description ?? '',
  location: item.location ?? '',
  coordinator: item.coordinator ?? '',
  targetAudience: item.targetAudience ?? '',
  isAllDay: item.isAllDay,
  startDate: isoDatePart(item.startsAt),
  startTime: item.isAllDay ? '' : isoTimePart(item.startsAt),
  endDate: isoDatePart(item.endsAt),
  endTime: item.isAllDay ? '' : isoTimePart(item.endsAt),
  recurrence: intToText(item.recurrence),
  recursUntil: isoDatePart(item.recursUntil),
  reminderMinutes: idToText(item.reminderMinutes),
  status: idToText(item.status),
})

/** The JSON body of an add: an all-day item covers its days whole; a last day of the repeats only for a recurring item. */
export const toCalendarItemInput = (v: CalendarItemFormValues): CalendarItemInput => {
  const recurrence = toPositiveInt(v.recurrence) ?? 0
  return {
    categoryId: toPositiveInt(v.categoryId),
    title: v.title.trim(),
    description: emptyToUndefined(v.description),
    location: emptyToUndefined(v.location),
    coordinator: emptyToUndefined(v.coordinator),
    targetAudience: emptyToUndefined(v.targetAudience),
    isAllDay: v.isAllDay,
    startsAt: joinDateTime(v.startDate, v.isAllDay ? '00:00' : v.startTime),
    endsAt: joinDateTime(v.endDate, v.isAllDay ? '23:59' : v.endTime),
    recurrence,
    recursUntil: recurrence === 0 ? undefined : emptyToUndefined(v.recursUntil),
    reminderMinutes: toPositiveInt(v.reminderMinutes),
    status: toPositiveInt(v.status) ?? 1,
  }
}

/** The JSON body of an update: the form and the id. */
export const toCalendarItemUpdateInput = (id: number, v: CalendarItemFormValues): CalendarItemUpdateInput => ({ ...toCalendarItemInput(v), id })
